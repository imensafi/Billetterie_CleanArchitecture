using Billetterie.Application.Interfaces;
using Billetterie.Infrastructure.Persistence;
using Billetterie.Infrastructure.Repositories;
using Billetterie.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billetterie.Infrastructure
{
    public static class DependencyInjection
    {
        // Enregistre tout ce qui touche à l'extérieur : base de données, Identity, JWT, repositories, Unit of Work
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationContext>(
                options => options.UseSqlServer(configuration.GetConnectionString("cnx")));

            services
                .AddIdentityCore<ApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationContext>();

            services.AddScoped<ITokenService, TokenService>();

            services.AddScoped<ILieuRepository, LieuRepository>();
            services.AddScoped<IArtisteRepository, ArtisteRepository>();
            services.AddScoped<IEvenementRepository, EvenementRepository>();
            services.AddScoped<ITypeBilletRepository, TypeBilletRepository>();
            services.AddScoped<ISpectateurRepository, SpectateurRepository>();
            services.AddScoped<IAchatRepository, AchatRepository>();
            services.AddScoped<IPointVenteRepository, PointVenteRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddSingleton<IQrCodeService, QrCodeService>();
            services.AddHostedService<ReservationsExpireesService>();

            return services;
        }

        // Applique les migrations puis insère les données de démonstration
        public static async Task InitialiseDatabaseAsync(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationContext>();
            await db.Database.MigrateAsync();
            await IdentitySeeder.SeedAsync(scope.ServiceProvider);
            await DataSeeder.SeedAsync(scope.ServiceProvider);
        }
    }
}
