using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface ITypeBilletRepository
    {
        Task<PagedResult<TypeBillet>> GetByEvenementAsync(int evenementId, int page, int pageSize);
        Task<TypeBillet?> GetByIdAsync(int id);
        Task<TypeBillet?> GetWithEvenementAsync(int id);   // lecture seule, avec l'événement
        Task<TypeBillet> AddAsync(TypeBillet typeBillet);
        Task UpdateAsync(TypeBillet typeBillet);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasAchatsAsync(int id);
        Task<int> SumQuantiteTotaleAsync(int evenementId, int? excludeTypeBilletId = null);
    }
}