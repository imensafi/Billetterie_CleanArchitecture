using Billetterie.Application.DTOs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class ArtisteRepository : IArtisteRepository
    {
        private readonly ApplicationContext context;

        public ArtisteRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<PagedResult<Artiste>> GetPagedAsync(int page, int pageSize)
        {
            return await context.Artistes
                .AsNoTracking()
                .OrderBy(a => a.Nom)
                .ToPagedResultAsync(page, pageSize);
        }

        public async Task<Artiste?> GetByIdAsync(int id)
        {
            return await context.Artistes.FindAsync(id);
        }

        public async Task<Artiste> AddAsync(Artiste artiste)
        {
            await context.Artistes.AddAsync(artiste);
            return artiste;
        }

       public Task UpdateAsync(Artiste artiste)
{
    context.Artistes.Update(artiste);
    return Task.CompletedTask;
}
        public async Task<bool> DeleteAsync(int id)
        {
            var artiste = await context.Artistes.FindAsync(id);
            if (artiste == null) return false;

            context.Artistes.Remove(artiste);
            return true;
        }

        public async Task<bool> HasEvenementsAsync(int id)
        {
            return await context.Evenements.AnyAsync(e => e.ArtisteId == id);
        }
    }
}