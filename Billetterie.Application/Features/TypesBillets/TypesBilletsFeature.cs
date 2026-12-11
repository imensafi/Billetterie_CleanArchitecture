using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Domain.Models;
using Billetterie.Application.Interfaces;
using MediatR;

namespace Billetterie.Application.Features.TypesBillets
{
    public record GetTypeBilletByIdQuery(int Id) : IRequest<TypeBilletDto>;

    public record CreateTypeBilletCommand(TypeBilletCreateDto Data) : IRequest<TypeBilletDto>;
    public record UpdateTypeBilletCommand(int Id, TypeBilletUpdateDto Data) : IRequest;
    public record DeleteTypeBilletCommand(int Id) : IRequest;

    public class GetTypeBilletByIdQueryHandler(ITypeBilletRepository typesBillets, IMapper mapper)
        : IRequestHandler<GetTypeBilletByIdQuery, TypeBilletDto>
    {
        public async Task<TypeBilletDto> Handle(GetTypeBilletByIdQuery request, CancellationToken ct)
        {
            var typeBillet = await typesBillets.GetByIdAsync(request.Id) ?? throw new NotFoundException();
            return mapper.Map<TypeBilletDto>(typeBillet);
        }
    }

    // Backlog 2 : créer un type de billet (tarif + quantité)
    public class CreateTypeBilletCommandHandler(
        ITypeBilletRepository typesBillets, IEvenementRepository evenements, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<CreateTypeBilletCommand, TypeBilletDto>
    {
        public async Task<TypeBilletDto> Handle(CreateTypeBilletCommand request, CancellationToken ct)
        {
            var dto = request.Data;
            var evenement = await evenements.GetDetailAsync(dto.EvenementId)
                ?? throw new ValidationFailedException(nameof(dto.EvenementId), "L'événement indiqué n'existe pas.");

            // Règle : la somme des billets ne dépasse pas la capacité du lieu
            var dejaPrevu = await typesBillets.SumQuantiteTotaleAsync(dto.EvenementId);
            if (dejaPrevu + dto.QuantiteTotale > evenement.Lieu!.Capacite)
            {
                throw new ValidationFailedException(nameof(dto.QuantiteTotale),
                    $"La capacité du lieu ({evenement.Lieu.Capacite}) serait dépassée : {evenement.Lieu.Capacite - dejaPrevu} place(s) restante(s).");
            }

            var typeBillet = mapper.Map<TypeBillet>(dto);
            await typesBillets.AddAsync(typeBillet);
            await uow.SaveChangesAsync(ct);
            return mapper.Map<TypeBilletDto>(typeBillet);
        }
    }

    public class UpdateTypeBilletCommandHandler(
        ITypeBilletRepository typesBillets, IEvenementRepository evenements, IUnitOfWork uow, IMapper mapper)
        : IRequestHandler<UpdateTypeBilletCommand>
    {
        public async Task Handle(UpdateTypeBilletCommand request, CancellationToken ct)
        {
            var dto = request.Data;
            var typeBillet = await typesBillets.GetByIdAsync(request.Id) ?? throw new NotFoundException();

            // Billets déjà vendus (ou réservés) = total - restant
            var vendus = typeBillet.QuantiteTotale - typeBillet.QuantiteRestante;
            if (dto.QuantiteTotale < vendus)
            {
                throw new ValidationFailedException(nameof(dto.QuantiteTotale),
                    $"{vendus} billet(s) sont déjà vendus : la quantité totale ne peut pas être inférieure.");
            }

            var evenement = await evenements.GetDetailAsync(typeBillet.EvenementId);
            var autres = await typesBillets.SumQuantiteTotaleAsync(typeBillet.EvenementId, request.Id);
            if (autres + dto.QuantiteTotale > evenement!.Lieu!.Capacite)
            {
                throw new ValidationFailedException(nameof(dto.QuantiteTotale),
                    $"La capacité du lieu ({evenement.Lieu.Capacite}) serait dépassée.");
            }

            mapper.Map(dto, typeBillet);
            typeBillet.QuantiteRestante = dto.QuantiteTotale - vendus;
            await typesBillets.UpdateAsync(typeBillet);
            await uow.SaveChangesAsync(ct);
        }
    }

    public class DeleteTypeBilletCommandHandler(ITypeBilletRepository typesBillets, IUnitOfWork uow)
        : IRequestHandler<DeleteTypeBilletCommand>
    {
        public async Task Handle(DeleteTypeBilletCommand request, CancellationToken ct)
        {
            if (await typesBillets.GetByIdAsync(request.Id) == null) throw new NotFoundException();
            if (await typesBillets.HasAchatsAsync(request.Id))
                throw new ConflictException("Des achats existent pour ce type de billet : suppression impossible.");

            await typesBillets.DeleteAsync(request.Id);
            await uow.SaveChangesAsync(ct);
        }
    }
}
