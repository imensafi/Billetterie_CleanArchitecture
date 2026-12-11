using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;

namespace Billetterie.Infrastructure.Services
{
    public interface ITokenService
    {
        (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, IList<string> roles);
    }
}
