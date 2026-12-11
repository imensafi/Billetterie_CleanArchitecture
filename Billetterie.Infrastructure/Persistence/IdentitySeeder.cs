using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Billetterie.Infrastructure.Persistence
{
    public static class IdentitySeeder
    {
        // Crée les rôles et le compte administrateur de démonstration s'ils n'existent pas
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();

            foreach (var role in new[] { AppRoles.Admin, AppRoles.Spectateur })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var email = configuration["SeedAdmin:Email"];
            var password = configuration["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

            var admin = await userManager.FindByEmailAsync(email);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Nom = "Administrateur",
                    Prenom = "Compte"
                };

                var result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Création de l'admin impossible : " +
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            }
        }
    }
}
