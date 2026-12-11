using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class PointVenteRepository : IPointVenteRepository
    {
        private readonly ApplicationContext context;

        public PointVenteRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<PagedResult<PointDeVente>> GetPagedAsync(int page, int pageSize, string? ville)
        {
            var query = context.PointsVente.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(ville))
            {
                var v = ville.Trim();
                query = query.Where(p => p.Ville.Contains(v));
            }

            return await query
                .OrderBy(p => p.Ville).ThenBy(p => p.Nom)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<List<PointDeVente>> GetAllAsync()
        {
            return await context.PointsVente.AsNoTracking().ToListAsync();
        }

        public async Task<PointDeVente?> GetByIdAsync(int id)
        {
            return await context.PointsVente.FindAsync(id);
        }

        public async Task<PointDeVente> AddAsync(PointDeVente pointDeVente)
        {
            await context.PointsVente.AddAsync(pointDeVente);
            return pointDeVente;
        }

        public Task UpdateAsync(PointDeVente pointDeVente)
        {
            context.PointsVente.Update(pointDeVente);
            return Task.CompletedTask;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var point = await context.PointsVente.FindAsync(id);
            if (point == null) return false;

            context.PointsVente.Remove(point);
            return true;
        }

        public async Task<bool> HasAchatsAsync(int id)
        {
            return await context.Achats.AnyAsync(a => a.PointDeVenteId == id);
        }
    }
}
