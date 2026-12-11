using Microsoft.AspNetCore.Identity;

namespace Billetterie.Infrastructure.Persistence
{
    public class ApplicationUser : IdentityUser
    {
        public string Nom { get; set; } = string.Empty;

        public string Prenom { get; set; } = string.Empty;
    }
}
