using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class EvenementRepository : IEvenementRepository
    {
        private readonly ApplicationContext context;

        public EvenementRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<PagedResult<Evenement>> GetPagedAsync(
            DateTime? date, int? lieuId, string? recherche, int page, int pageSize)
        {
            var query = context.Evenements
                .AsNoTracking()
                .Include(e => e.Lieu)
                .Include(e => e.Artiste)
                .Include(e => e.TypesBillets)
                .AsQueryable();

            if (date.HasValue)
            {
                var debut = date.Value.Date;
                var fin = debut.AddDays(1);
                query = query.Where(e => e.DateDebut >= debut && e.DateDebut < fin);
            }

            if (lieuId.HasValue)
            {
                query = query.Where(e => e.LieuId == lieuId.Value);
            }

            if (!string.IsNullOrWhiteSpace(recherche))
            {
                var texte = recherche.Trim();
                query = query.Where(e =>
                    e.Titre.Contains(texte) ||
                    (e.Artiste != null && e.Artiste.Nom.Contains(texte)) ||
                    e.Lieu!.Nom.Contains(texte) ||
                    e.Lieu!.Ville.Contains(texte));
            }

            return await query
                .OrderBy(e => e.DateDebut)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<Evenement?> GetByIdAsync(int id)
        {
            return await context.Evenements.FindAsync(id);
        }

        public async Task<Evenement?> GetDetailAsync(int id)
        {
            return await context.Evenements
                .AsNoTracking()
                .Include(e => e.Lieu)
                .Include(e => e.Artiste)
                .Include(e => e.TypesBillets)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Evenement> AddAsync(Evenement evenement)
        {
            await context.Evenements.AddAsync(evenement);
            return evenement;
        }

        public async Task UpdateAsync(Evenement evenement)
        {
            context.Evenements.Update(evenement);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var evenement = await context.Evenements.FindAsync(id);
            if (evenement == null) return false;

            context.Evenements.Remove(evenement);
            return true;
        }

        public async Task<bool> HasTypesBilletsAsync(int id)
        {
            return await context.TypesBillets.AnyAsync(t => t.EvenementId == id);
        }
    }
}