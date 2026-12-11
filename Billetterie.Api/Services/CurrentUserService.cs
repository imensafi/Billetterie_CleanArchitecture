using System.Security.Claims;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;

namespace Billetterie.Api.Services
{
    // Lit l'utilisateur dans le token JWT de la requête HTTP courante
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor accessor;

        public CurrentUserService(IHttpContextAccessor accessor)
        {
            this.accessor = accessor;
        }

        public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        public bool IsAdmin => accessor.HttpContext?.User.IsInRole(AppRoles.Admin) ?? false;
    }
}
