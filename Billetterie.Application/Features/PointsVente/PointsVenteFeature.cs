using AutoMapper;
using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using MediatR;

namespace Billetterie.Application.Features.PointsVente
{
    // ---- Queries ----
    public record GetPointsVenteQuery(int Page, int PageSize, string? Ville) : IRequest<PagedResult<PointVenteDto>>;
    public record GetPointVenteByIdQuery(int Id) : IRequest<PointVenteDto>;

    // Points de vente triés du plus proche au plus éloigné.
    // Position = latitude/longitude fournies, sinon domicile enregistré du spectateur connecté.
    public record GetPointsVenteProchesQuery(double? Latitude, double? Longitude, int Limite, double? RayonKm)
        : IRequest<List<PointVenteProcheDto>>;

    // ---- Commands ----
    public record CreatePointVenteCommand(PointVenteCreateDto Data) : IRequest<PointVenteDto>;
    public record UpdatePointVenteCommand(int Id, PointVenteCreateDto Data) : IRequest;
    public record DeletePointVenteCommand(int Id) : IRequest;

    public class GetPointsVenteQueryHandler(IPointVenteRepository points, IMapper mapper)
        : IRequestHandler<GetPointsVenteQuery, PagedResult<PointVenteDto>>
    {
        public async Task<PagedResult<PointVenteDto>> Handle(GetPointsVenteQuery request, CancellationToken ct)
        {
            var result = await points.GetPagedAsync(request.Page, request.PageSize, request.Ville);
            return result.ConvertItems<PointVenteDto>(items => mapper.Map<List<PointVenteDto>>(items));
        }
    }

    public class GetPointVenteByIdQueryHandler(IPointVenteRepository points, IMapper mapper)
        : IRequestHandler<GetPointVenteByIdQuery, PointVenteDto>
    {
        public async Task<PointVenteDto> Handle(GetPointVenteByIdQuery request, CancellationToken ct)
        {
            var point = await points.GetByIdAsync(request.Id) ?? throw new NotFoundException();
            return mapper.Map<PointVenteDto>(point);
        }
    }

    public class GetPointsVenteProchesQueryHandler(
        IPointVenteRepository points, ISpectateurRepository spectateurs, ICurrentUserService user)
        : IRequestHandler<GetPointsVenteProchesQuery, List<PointVenteProcheDto>>
    {
        public async Task<List<PointVenteProcheDto>> Handle(GetPointsVenteProchesQuery request, CancellationToken ct)
        {
            var latitude = request.Latitude;
            var longitude = request.Longitude;

            if (latitude == null || longitude == null)
            {
                var spectateur = await SpectateurCourantProche.GetAsync(user, spectateurs);
                latitude = spectateur?.DomicileLatitude;
                longitude = spectateur?.DomicileLongitude;
            }

            if (latitude == null || longitude == null)
                throw new BusinessRuleException(
                    "Indiquez votre position (latitude et longitude) ou enregistrez votre domicile dans votre profil.");

            if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
                throw new BusinessRuleException("Coordonnées GPS invalides.");

            var limite = Math.Clamp(request.Limite, 1, 20);
            var lat = latitude.Value;
            var lon = longitude.Value;

            var tous = await points.GetAllAsync();
            var proches = tous
                .Select(p => new PointVenteProcheDto
                {
                    Id = p.Id,
                    Nom = p.Nom,
                    Adresse = p.Adresse,
                    Ville = p.Ville,
                    Latitude = p.Latitude,
                    Longitude = p.Longitude,
                    Telephone = p.Telephone,
                    Horaires = p.Horaires,
                    DistanceKm = Math.Round(Geo.DistanceKm(lat, lon, p.Latitude, p.Longitude), 1)
                })
                .Where(p => request.RayonKm == null || p.DistanceKm <= request.RayonKm)
                .OrderBy(p => p.DistanceKm)
                .Take(limite)
                .ToList();

            return proches;
        }
    }

    internal static class SpectateurCourantProche
    {
        public static async Task<Spectateur?> GetAsync(ICurrentUserService user, ISpectateurRepository spectateurs)
        {
            return user.UserId == null ? null : await spectateurs.GetByUserIdAsync(user.UserId);
        }
    }

    public class CreatePointVenteCommandHandler(IPointVenteRepository points, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<CreatePointVenteCommand, PointVenteDto>
    {
        public async Task<PointVenteDto> Handle(CreatePointVenteCommand request, CancellationToken ct)
        {
            var point = mapper.Map<PointDeVente>(request.Data);
            await points.AddAsync(point);
            await uow.SaveChangesAsync(ct);
            return mapper.Map<PointVenteDto>(point);
        }
    }

    public class UpdatePointVenteCommandHandler(IPointVenteRepository points, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<UpdatePointVenteCommand>
    {
        public async Task Handle(UpdatePointVenteCommand request, CancellationToken ct)
        {
            var point = await points.GetByIdAsync(request.Id) ?? throw new NotFoundException();
            mapper.Map(request.Data, point);
            await points.UpdateAsync(point);
            await uow.SaveChangesAsync(ct);
        }
    }

    public class DeletePointVenteCommandHandler(IPointVenteRepository points, IUnitOfWork uow)
        : IRequestHandler<DeletePointVenteCommand>
    {
        public async Task Handle(DeletePointVenteCommand request, CancellationToken ct)
        {
            if (await points.GetByIdAsync(request.Id) == null) throw new NotFoundException();
            if (await points.HasAchatsAsync(request.Id))
                throw new ConflictException("Des réservations existent pour ce point de vente : suppression impossible.");

            await points.DeleteAsync(request.Id);
            await uow.SaveChangesAsync(ct);
        }
    }
}
