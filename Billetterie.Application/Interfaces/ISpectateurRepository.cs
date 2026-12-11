using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface ISpectateurRepository
    {
        Task<Spectateur?> GetByUserIdAsync(string userId);
        Task<Spectateur> AddAsync(Spectateur spectateur);
        Task<bool> UpdateDomicileAsync(int spectateurId, string? adresse, double latitude, double longitude);
    }
}
