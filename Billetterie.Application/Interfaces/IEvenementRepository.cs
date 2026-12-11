using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface IEvenementRepository
    {
        Task<PagedResult<Evenement>> GetPagedAsync(DateTime? date, int? lieuId, string? recherche, int page, int pageSize);
        Task<Evenement?> GetByIdAsync(int id);          // suivi par EF, sans relations (pour modifier)
        Task<Evenement?> GetDetailAsync(int id);        // lecture seule, avec lieu et types de billets
        Task<Evenement> AddAsync(Evenement evenement);
        Task UpdateAsync(Evenement evenement);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasTypesBilletsAsync(int id);
    }
}
