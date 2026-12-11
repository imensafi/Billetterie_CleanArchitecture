using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface IAchatRepository
    {
        Task<Achat?> GetByIdAsync(int id);
        Task<Achat?> GetByCodeAsync(string codeBillet);
        Task<PagedResult<Achat>> GetBySpectateurAsync(int spectateurId, int page, int pageSize);
        Task<PagedResult<Achat>> GetAllAsync(int page, int pageSize);

        // Retourne null si le stock est insuffisant.
        // Paiement en ligne => Confirme ; PointDeVente => Reserve (avec date d'expiration).
        Task<Achat?> CreerAsync(int typeBilletId, int spectateurId, int quantite, ModePaiement modePaiement,
            int? pointDeVenteId, DateTime? reservationExpireLe);

        // Annule un achat Confirme ou Reserve et remet les billets en vente. False si introuvable / déjà annulé / utilisé.
        Task<bool> AnnulerAsync(int achatId);

        // Reserve -> Confirme (paiement encaissé au point de vente)
        Task<bool> ConfirmerPaiementAsync(int achatId, string referencePaiement, DateTime datePaiement);

        // Confirme -> Utilise (QR code scanné à l'entrée)
        Task<bool> MarquerUtiliseAsync(int achatId);

        // Pour les anciens achats créés sans code
        Task<bool> AssignerCodeAsync(int achatId, string codeBillet);

        // Annule les réservations non payées dont la date limite est dépassée et remet les billets en vente
        Task<int> ExpirerReservationsAsync(DateTime maintenant);

        Task<(decimal Recettes, int BilletsVendus)> GetStatistiquesAsync(int evenementId);
    }
}
