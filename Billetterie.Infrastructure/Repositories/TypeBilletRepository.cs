using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class TypeBilletRepository : ITypeBilletRepository
    {
        private readonly ApplicationContext context;

        public TypeBilletRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<PagedResult<TypeBillet>> GetByEvenementAsync(int evenementId, int page, int pageSize)
        {
            return await context.TypesBillets
                .AsNoTracking()
                .Where(t => t.EvenementId == evenementId)
                .OrderBy(t => t.Tarif)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<TypeBillet?> GetByIdAsync(int id)
        {
            return await context.TypesBillets.FindAsync(id);
        }

        public async Task<TypeBillet?> GetWithEvenementAsync(int id)
        {
            return await context.TypesBillets
                .AsNoTracking()
                .Include(t => t.Evenement)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<TypeBillet> AddAsync(TypeBillet typeBillet)
        {
            await context.TypesBillets.AddAsync(typeBillet);
            return typeBillet;
        }

        public async Task UpdateAsync(TypeBillet typeBillet)
        {
            context.TypesBillets.Update(typeBillet);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var typeBillet = await context.TypesBillets.FindAsync(id);
            if (typeBillet == null) return false;

            context.TypesBillets.Remove(typeBillet);
            return true;
        }

        public async Task<bool> HasAchatsAsync(int id)
        {
            return await context.Achats.AnyAsync(a => a.TypeBilletId == id);
        }

        public async Task<int> SumQuantiteTotaleAsync(int evenementId, int? excludeTypeBilletId = null)
        {
            return await context.TypesBillets
                .Where(t => t.EvenementId == evenementId && t.Id != excludeTypeBilletId)
                .SumAsync(t => t.QuantiteTotale);
        }
    }
}