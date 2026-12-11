using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Domain.Models;
using Billetterie.Application.Interfaces;
using MediatR;

namespace Billetterie.Application.Features.Lieux
{
    // ---- Queries (lecture) ----
    public record GetLieuxQuery(int Page, int PageSize) : IRequest<PagedResult<LieuDto>>;
    public record GetLieuByIdQuery(int Id) : IRequest<LieuDto>;

    // ---- Commands (écriture) ----
    public record CreateLieuCommand(LieuCreateDto Data) : IRequest<LieuDto>;
    public record UpdateLieuCommand(int Id, LieuCreateDto Data) : IRequest;
    public record DeleteLieuCommand(int Id) : IRequest;

    public class GetLieuxQueryHandler(ILieuRepository lieux, IMapper mapper)
        : IRequestHandler<GetLieuxQuery, PagedResult<LieuDto>>
    {
        public async Task<PagedResult<LieuDto>> Handle(GetLieuxQuery request, CancellationToken ct)
        {
            var result = await lieux.GetPagedAsync(request.Page, request.PageSize);
            return result.ConvertItems<LieuDto>(items => mapper.Map<List<LieuDto>>(items));
        }
    }

    public class GetLieuByIdQueryHandler(ILieuRepository lieux, IMapper mapper)
        : IRequestHandler<GetLieuByIdQuery, LieuDto>
    {
        public async Task<LieuDto> Handle(GetLieuByIdQuery request, CancellationToken ct)
        {
            var lieu = await lieux.GetByIdAsync(request.Id) ?? throw new NotFoundException();
            return mapper.Map<LieuDto>(lieu);
        }
    }

    public class CreateLieuCommandHandler(ILieuRepository lieux, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<CreateLieuCommand, LieuDto>
    {
        public async Task<LieuDto> Handle(CreateLieuCommand request, CancellationToken ct)
        {
            var lieu = mapper.Map<Lieu>(request.Data);
            await lieux.AddAsync(lieu);
            await uow.SaveChangesAsync(ct);
            return mapper.Map<LieuDto>(lieu);
        }
    }

    public class UpdateLieuCommandHandler(ILieuRepository lieux, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<UpdateLieuCommand>
    {
        public async Task Handle(UpdateLieuCommand request, CancellationToken ct)
        {
            var lieu = await lieux.GetByIdAsync(request.Id) ?? throw new NotFoundException();
            mapper.Map(request.Data, lieu);
            await lieux.UpdateAsync(lieu);
            await uow.SaveChangesAsync(ct);
        }
    }

    public class DeleteLieuCommandHandler(ILieuRepository lieux, IUnitOfWork uow)
        : IRequestHandler<DeleteLieuCommand>
    {
        public async Task Handle(DeleteLieuCommand request, CancellationToken ct)
        {
            if (await lieux.GetByIdAsync(request.Id) == null) throw new NotFoundException();
            if (await lieux.HasEvenementsAsync(request.Id))
                throw new ConflictException("Ce lieu accueille des événements : suppression impossible.");

            await lieux.DeleteAsync(request.Id);
            await uow.SaveChangesAsync(ct);
        }
    }
}
