using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Repositories
{
    public class SpectateurRepository : ISpectateurRepository
    {
        private readonly ApplicationContext context;

        public SpectateurRepository(ApplicationContext context)
        {
            this.context = context;
        }

        public async Task<Spectateur?> GetByUserIdAsync(string userId)
        {
            return await context.Spectateurs
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task<bool> UpdateDomicileAsync(int spectateurId, string? adresse, double latitude, double longitude)
        {
            var modifies = await context.Spectateurs
                .Where(s => s.Id == spectateurId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.DomicileAdresse, adresse)
                    .SetProperty(x => x.DomicileLatitude, (double?)latitude)
                    .SetProperty(x => x.DomicileLongitude, (double?)longitude));

            return modifies > 0;
        }

        public async Task<Spectateur> AddAsync(Spectateur spectateur)
        {
            await context.Spectateurs.AddAsync(spectateur);
            return spectateur;
        }
    }
}
