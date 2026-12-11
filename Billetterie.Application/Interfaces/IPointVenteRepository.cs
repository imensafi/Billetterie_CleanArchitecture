using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface IPointVenteRepository
    {
        Task<PagedResult<PointDeVente>> GetPagedAsync(int page, int pageSize, string? ville);
        Task<List<PointDeVente>> GetAllAsync();
        Task<PointDeVente?> GetByIdAsync(int id);
        Task<PointDeVente> AddAsync(PointDeVente pointDeVente);
        Task UpdateAsync(PointDeVente pointDeVente);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasAchatsAsync(int id);
    }
}
