using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class LieuRepository : ILieuRepository
    {
        private readonly ApplicationContext context;

        public LieuRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<PagedResult<Lieu>> GetPagedAsync(int page, int pageSize)
        {
            return await context.Lieux
                .AsNoTracking()
                .OrderBy(l => l.Nom)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<Lieu?> GetByIdAsync(int id)
        {
            return await context.Lieux.FindAsync(id);
        }

        public async Task<Lieu> AddAsync(Lieu lieu)
        {
            await context.Lieux.AddAsync(lieu);
            return lieu;
        }

        public async Task UpdateAsync(Lieu lieu)
        {
            context.Lieux.Update(lieu);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var lieu = await context.Lieux.FindAsync(id);
            if (lieu == null) return false;

            context.Lieux.Remove(lieu);
            return true;
        }

        public async Task<bool> HasEvenementsAsync(int id)
        {
            return await context.Evenements.AnyAsync(e => e.LieuId == id);
        }
    }
}
