using System.Text;
using System.Text.Json.Serialization;
using Billetterie.Api.Middleware;
using Billetterie.Api.Services;
using Billetterie.Application;
using Billetterie.Application.Interfaces;
using Billetterie.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;

namespace Billetterie.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // 1. Dossier des photos (uploads)
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads"));

            var builder = WebApplication.CreateBuilder(args);

            // 2. Contrôleurs (Enum -> String pour que le Front lise "Reserve" et pas "2")
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            // 3. Couches Application (MediatR, AutoMapper) et Infrastructure (EF Core, Identity, Repositories)
            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);

            // 4. Utilisateur courant (lu dans le token)
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

            // 5. Erreurs métier -> ProblemDetails (404, 409, 400, 403)
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

            // 6. Authentification JWT
            var jwtKey = builder.Configuration["Jwt:Key"]
                         ?? throw new InvalidOperationException("Jwt:Key manquant dans la configuration.");

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        ClockSkew = TimeSpan.Zero
                    };
                });
            builder.Services.AddAuthorization();

            // 7. Swagger
            builder.Services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Collez uniquement le token JWT (sans le mot Bearer)"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            // 8. CORS : Autoriser le Front (Next.js sur le port 3000)
            var origines = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                           ?? new[] { "http://localhost:5173", "http://localhost:3000" };
            builder.Services.AddCors(options =>
                options.AddPolicy("ReactApp", policy =>
                    policy.WithOrigins(origines)
                          .AllowAnyHeader()
                          .AllowAnyMethod()));

            // OPTIONNEL : Enregistrer le service de nettoyage automatique des réservations
            // builder.Services.AddHostedService<ReservationExpirationService>();

            var app = builder.Build();

            // 9. Migrations + données initiales (rôles, admin, données de démonstration)
            await app.Services.InitialiseDatabaseAsync();

            // 10. Gestion globale des erreurs métier
            app.UseExceptionHandler();

            // 11. Swagger (toujours actif, ou uniquement en dev)
            app.UseSwagger();
            app.UseSwaggerUI();

            // 12. HTTPS : À désactiver en dev pour éviter les erreurs de redirection HTTP -> HTTPS
            if (!app.Environment.IsDevelopment())
            {
                app.UseHttpsRedirection();
            }

            // 13. Fichiers statiques (images uploadées)
            app.UseStaticFiles();

            // 14. IMPORTANT : CORS AVANT l'authentification
            // Sans cela, l'erreur 401 peut apparaître avant que le navigateur ne reçoive le header CORS.
            app.UseCors("ReactApp");

            // 15. Authentification et Autorisation
            app.UseAuthentication();
            app.UseAuthorization();

            // 16. Contrôleurs
            app.MapControllers();

            app.Run();
        }
    }
}