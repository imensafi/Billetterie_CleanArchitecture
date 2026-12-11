using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Domain.Models;
using Billetterie.Application.Interfaces;
using MediatR;

namespace Billetterie.Application.Features.Evenements
{
    // ---- Queries ----
    public record GetEvenementsQuery(DateTime? Date, int? LieuId, string? Recherche, int Page, int PageSize) : IRequest<PagedResult<EvenementDto>>;
    public record GetEvenementByIdQuery(int Id) : IRequest<EvenementDetailDto>;
    public record GetTypesBilletsEvenementQuery(int EvenementId, int Page, int PageSize) : IRequest<PagedResult<TypeBilletDto>>;
    public record GetStatistiquesEvenementQuery(int EvenementId) : IRequest<StatistiquesEvenementDto>;

    // ---- Commands ----
    public record CreateEvenementCommand(EvenementCreateDto Data) : IRequest<EvenementDto>;
    public record UpdateEvenementCommand(int Id, EvenementCreateDto Data) : IRequest;
    public record DeleteEvenementCommand(int Id) : IRequest;

    public class GetEvenementsQueryHandler(IEvenementRepository evenements, IMapper mapper)
        : IRequestHandler<GetEvenementsQuery, PagedResult<EvenementDto>>
    {
        public async Task<PagedResult<EvenementDto>> Handle(GetEvenementsQuery request, CancellationToken ct)
        {
            var result = await evenements.GetPagedAsync(request.Date, request.LieuId, request.Recherche, request.Page, request.PageSize);
            return result.ConvertItems<EvenementDto>(items => mapper.Map<List<EvenementDto>>(items));
        }
    }

    public class GetEvenementByIdQueryHandler(IEvenementRepository evenements, IMapper mapper)
        : IRequestHandler<GetEvenementByIdQuery, EvenementDetailDto>
    {
        public async Task<EvenementDetailDto> Handle(GetEvenementByIdQuery request, CancellationToken ct)
        {
            var evenement = await evenements.GetDetailAsync(request.Id) ?? throw new NotFoundException();
            return mapper.Map<EvenementDetailDto>(evenement);
        }
    }

    public class GetTypesBilletsEvenementQueryHandler(
        IEvenementRepository evenements, ITypeBilletRepository typesBillets, IMapper mapper)
        : IRequestHandler<GetTypesBilletsEvenementQuery, PagedResult<TypeBilletDto>>
    {
        public async Task<PagedResult<TypeBilletDto>> Handle(GetTypesBilletsEvenementQuery request, CancellationToken ct)
        {
            if (await evenements.GetByIdAsync(request.EvenementId) == null) throw new NotFoundException();

            var result = await typesBillets.GetByEvenementAsync(request.EvenementId, request.Page, request.PageSize);
            return result.ConvertItems<TypeBilletDto>(items => mapper.Map<List<TypeBilletDto>>(items));
        }
    }

    // Backlog 8 : recettes et taux de remplissage d'un événement
    public class GetStatistiquesEvenementQueryHandler(
        IEvenementRepository evenements, ITypeBilletRepository typesBillets, IAchatRepository achats)
        : IRequestHandler<GetStatistiquesEvenementQuery, StatistiquesEvenementDto>
    {
        public async Task<StatistiquesEvenementDto> Handle(GetStatistiquesEvenementQuery request, CancellationToken ct)
        {
            var evenement = await evenements.GetDetailAsync(request.EvenementId) ?? throw new NotFoundException();

            var (recettes, vendus) = await achats.GetStatistiquesAsync(request.EvenementId);
            var total = await typesBillets.SumQuantiteTotaleAsync(request.EvenementId);

            return new StatistiquesEvenementDto
            {
                EvenementId = request.EvenementId,
                Titre = evenement.Titre,
                Recettes = recettes,
                BilletsVendus = vendus,
                QuantiteTotale = total,
                TauxRemplissage = total > 0 ? Math.Round(vendus * 100m / total, 2) : 0,
                ImageUrl = evenement.Artiste?.ImageUrl
            };
        }
    }

    public class CreateEvenementCommandHandler(
        IEvenementRepository evenements, ILieuRepository lieux, IArtisteRepository artistes,
        IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<CreateEvenementCommand, EvenementDto>
    {
        public async Task<EvenementDto> Handle(CreateEvenementCommand request, CancellationToken ct)
        {
            var dto = request.Data;
            if (await lieux.GetByIdAsync(dto.LieuId) == null)
                throw new ValidationFailedException(nameof(dto.LieuId), "Le lieu indiqué n'existe pas.");
            if (dto.ArtisteId.HasValue && await artistes.GetByIdAsync(dto.ArtisteId.Value) == null)
                throw new ValidationFailedException(nameof(dto.ArtisteId), "L'artiste indiqué n'existe pas.");

            var evenement = mapper.Map<Evenement>(dto);
            await evenements.AddAsync(evenement);
            await uow.SaveChangesAsync(ct);

            var detail = await evenements.GetDetailAsync(evenement.Id);
            return mapper.Map<EvenementDto>(detail);
        }
    }

    public class UpdateEvenementCommandHandler(
        IEvenementRepository evenements, ILieuRepository lieux, IArtisteRepository artistes,
        IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<UpdateEvenementCommand>
    {
        public async Task Handle(UpdateEvenementCommand request, CancellationToken ct)
        {
            var dto = request.Data;
            var evenement = await evenements.GetByIdAsync(request.Id) ?? throw new NotFoundException();

            if (await lieux.GetByIdAsync(dto.LieuId) == null)
                throw new ValidationFailedException(nameof(dto.LieuId), "Le lieu indiqué n'existe pas.");
            if (dto.ArtisteId.HasValue && await artistes.GetByIdAsync(dto.ArtisteId.Value) == null)
                throw new ValidationFailedException(nameof(dto.ArtisteId), "L'artiste indiqué n'existe pas.");

            mapper.Map(dto, evenement);
            await evenements.UpdateAsync(evenement);
            await uow.SaveChangesAsync(ct);
        }
    }

    public class DeleteEvenementCommandHandler(IEvenementRepository evenements, IUnitOfWork uow)
        : IRequestHandler<DeleteEvenementCommand>
    {
        public async Task Handle(DeleteEvenementCommand request, CancellationToken ct)
        {
            if (await evenements.GetByIdAsync(request.Id) == null) throw new NotFoundException();
            if (await evenements.HasTypesBilletsAsync(request.Id))
                throw new ConflictException("Cet événement possède des types de billets : supprimez-les d'abord.");

            await evenements.DeleteAsync(request.Id);
            await uow.SaveChangesAsync(ct);
        }
    }
}
