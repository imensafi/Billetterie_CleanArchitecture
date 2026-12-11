using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;

namespace Billetterie.Application.Interfaces
{
    public interface ILieuRepository
    {
        Task<PagedResult<Lieu>> GetPagedAsync(int page, int pageSize);
        Task<Lieu?> GetByIdAsync(int id);
        Task<Lieu> AddAsync(Lieu lieu);
        Task UpdateAsync(Lieu lieu);
        Task<bool> DeleteAsync(int id);
        Task<bool> HasEvenementsAsync(int id);
    }
}
