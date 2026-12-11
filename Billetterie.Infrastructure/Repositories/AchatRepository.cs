using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class AchatRepository : IAchatRepository
    {
        private readonly ApplicationContext context;

        public AchatRepository(ApplicationContext context)
        {
            this.context = context;
        }

        private IQueryable<Achat> AchatsAvecDetails()
        {
            return context.Achats
                .AsNoTracking()
                .Include(a => a.PointDeVente)
                .Include(a => a.TypeBillet!.Evenement!.Artiste);
        }

        public async Task<Achat?> GetByIdAsync(int id)
        {
            return await AchatsAvecDetails().FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<Achat?> GetByCodeAsync(string codeBillet)
        {
            return await AchatsAvecDetails().FirstOrDefaultAsync(a => a.CodeBillet == codeBillet);
        }

        public async Task<PagedResult<Achat>> GetBySpectateurAsync(int spectateurId, int page, int pageSize)
        {
            return await AchatsAvecDetails()
                .Where(a => a.SpectateurId == spectateurId)
                .OrderByDescending(a => a.DateAchat)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<PagedResult<Achat>> GetAllAsync(int page, int pageSize)
        {
            return await AchatsAvecDetails()
                .OrderByDescending(a => a.DateAchat)
                .ToPagedResultAsync(page, pageSize);
        }

        // Décrémente le stock et crée l'achat dans UNE SEULE transaction.
        // La condition QuantiteRestante >= quantite est vérifiée par la base : pas de survente possible.
        public async Task<Achat?> CreerAsync(int typeBilletId, int spectateurId, int quantite, ModePaiement modePaiement,
            int? pointDeVenteId, DateTime? reservationExpireLe)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            var modifies = await context.TypesBillets
                .Where(t => t.Id == typeBilletId && t.QuantiteRestante >= quantite)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.QuantiteRestante, t => t.QuantiteRestante - quantite));

            if (modifies == 0)
            {
                await transaction.RollbackAsync();
                return null;
            }

            var tarif = await context.TypesBillets
                .Where(t => t.Id == typeBilletId)
                .Select(t => t.Tarif)
                .FirstAsync();

            var maintenant = DateTime.Now;
            var enLigne = modePaiement != ModePaiement.PointDeVente;

            var achat = new Achat
            {
                DateAchat = maintenant,
                Quantite = quantite,
                MontantTotal = tarif * quantite,
                // Paiement en ligne (simulé) => billet payé tout de suite ; point de vente => réservation à payer sur place
                Statut = enLigne ? StatutAchat.Confirme : StatutAchat.Reserve,
                ModePaiement = modePaiement,
                CodeBillet = CodeBilletGenerator.Generer(),
                ReferencePaiement = enLigne ? CodeBilletGenerator.GenererReference("PAY") : null,
                DatePaiement = enLigne ? maintenant : null,
                PointDeVenteId = enLigne ? null : pointDeVenteId,
                ReservationExpireLe = enLigne ? null : reservationExpireLe,
                TypeBilletId = typeBilletId,
                SpectateurId = spectateurId
            };

            await context.Achats.AddAsync(achat);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return achat;
        }

        // Passe l'achat à "Annule" et remet les billets en vente, dans une seule transaction
        public async Task<bool> AnnulerAsync(int achatId)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            var achat = await context.Achats
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == achatId);

            if (achat == null)
            {
                await transaction.RollbackAsync();
                return false;
            }

            var modifies = await context.Achats
                .Where(a => a.Id == achatId && (a.Statut == StatutAchat.Confirme || a.Statut == StatutAchat.Reserve))
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Statut, StatutAchat.Annule));

            if (modifies == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }

            var quantite = achat.Quantite;
            await context.TypesBillets
                .Where(t => t.Id == achat.TypeBilletId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.QuantiteRestante, t => t.QuantiteRestante + quantite));

            await transaction.CommitAsync();
            return true;
        }

        // Reserve -> Confirme : une seule requête atomique (pas de double encaissement possible)
        public async Task<bool> ConfirmerPaiementAsync(int achatId, string referencePaiement, DateTime datePaiement)
        {
            var modifies = await context.Achats
                .Where(a => a.Id == achatId && a.Statut == StatutAchat.Reserve)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Statut, StatutAchat.Confirme)
                    .SetProperty(a => a.ReferencePaiement, referencePaiement)
                    .SetProperty(a => a.DatePaiement, datePaiement)
                    .SetProperty(a => a.ReservationExpireLe, (DateTime?)null));

            return modifies > 0;
        }

        // Confirme -> Utilise : un QR code ne peut être accepté qu'une seule fois
        public async Task<bool> MarquerUtiliseAsync(int achatId)
        {
            var modifies = await context.Achats
                .Where(a => a.Id == achatId && a.Statut == StatutAchat.Confirme)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Statut, StatutAchat.Utilise));

            return modifies > 0;
        }

        public async Task<bool> AssignerCodeAsync(int achatId, string codeBillet)
        {
            var modifies = await context.Achats
                .Where(a => a.Id == achatId && a.CodeBillet == null)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.CodeBillet, codeBillet));

            return modifies > 0;
        }

        // Réservations non payées à temps : annulées, billets remis en vente
        public async Task<int> ExpirerReservationsAsync(DateTime maintenant)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            var expirees = await context.Achats
                .Where(a => a.Statut == StatutAchat.Reserve && a.ReservationExpireLe != null && a.ReservationExpireLe < maintenant)
                .Select(a => new { a.Id, a.TypeBilletId, a.Quantite })
                .ToListAsync();

            var annulees = 0;
            foreach (var expiree in expirees)
            {
                var id = expiree.Id;
                var modifies = await context.Achats
                    .Where(a => a.Id == id && a.Statut == StatutAchat.Reserve)
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.Statut, StatutAchat.Annule));

                if (modifies == 0) continue; // payée entre-temps

                var typeId = expiree.TypeBilletId;
                var quantite = expiree.Quantite;
                await context.TypesBillets
                    .Where(t => t.Id == typeId)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.QuantiteRestante, t => t.QuantiteRestante + quantite));
                annulees++;
            }

            await transaction.CommitAsync();
            return annulees;
        }

        // Recettes = achats payés (Confirme / Utilise). Billets vendus = billets pris sur le stock (réservations incluses).
        public async Task<(decimal Recettes, int BilletsVendus)> GetStatistiquesAsync(int evenementId)
        {
            var achats = context.Achats
                .AsNoTracking()
                .Where(a => a.TypeBillet!.EvenementId == evenementId);

            var recettes = await achats
                .Where(a => a.Statut == StatutAchat.Confirme || a.Statut == StatutAchat.Utilise)
                .SumAsync(a => a.MontantTotal);

            var vendus = await achats
                .Where(a => a.Statut != StatutAchat.Annule)
                .SumAsync(a => a.Quantite);

            return (recettes, vendus);
        }
    }
}
