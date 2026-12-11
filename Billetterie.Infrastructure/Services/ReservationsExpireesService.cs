using Billetterie.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Billetterie.Infrastructure.Services
{
    // Tâche de fond : toutes les 5 minutes, annule les réservations non payées à temps
    // et remet leurs billets en vente.
    public class ReservationsExpireesService : BackgroundService
    {
        private static readonly TimeSpan Intervalle = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<ReservationsExpireesService> logger;

        public ReservationsExpireesService(IServiceScopeFactory scopeFactory, ILogger<ReservationsExpireesService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var achats = scope.ServiceProvider.GetRequiredService<IAchatRepository>();
                    var nombre = await achats.ExpirerReservationsAsync(DateTime.Now);

                    if (nombre > 0)
                        logger.LogInformation("{Nombre} réservation(s) expirée(s) annulée(s).", nombre);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Erreur pendant l'expiration des réservations.");
                }

                try
                {
                    await Task.Delay(Intervalle, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
