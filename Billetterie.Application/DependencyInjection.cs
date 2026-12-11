using AutoMapper;
using Billetterie.Application.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace Billetterie.Application
{
    public static class DependencyInjection
    {
        // Enregistre les services de la couche Application : MediatR (CQRS) et AutoMapper
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
            services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
            return services;
        }
    }
}
