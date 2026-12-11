using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface IArtisteRepository
    {
        Task<PagedResult<Artiste>> GetPagedAsync(int page, int pageSize);
        Task<Artiste?> GetByIdAsync(int id);
        Task<Artiste> AddAsync(Artiste artiste);
        Task UpdateAsync(Artiste artiste);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasEvenementsAsync(int id);
    }
}