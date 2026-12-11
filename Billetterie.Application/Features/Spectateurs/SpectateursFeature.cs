using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Interfaces;
using MediatR;

namespace Billetterie.Application.Features.Spectateurs
{
    public record GetMonProfilQuery : IRequest<SpectateurDto>;
    public record UpdateDomicileCommand(DomicileDto Data) : IRequest<SpectateurDto>;

    public class GetMonProfilQueryHandler(ISpectateurRepository spectateurs, ICurrentUserService user, IMapper mapper)
        : IRequestHandler<GetMonProfilQuery, SpectateurDto>
    {
        public async Task<SpectateurDto> Handle(GetMonProfilQuery request, CancellationToken ct)
        {
            var spectateur = user.UserId == null ? null : await spectateurs.GetByUserIdAsync(user.UserId);
            return mapper.Map<SpectateurDto>(spectateur ?? throw new NotFoundException("Aucune fiche spectateur pour ce compte."));
        }
    }

    // Enregistre le domicile : sert ensuite à proposer le point de vente le plus proche
    public class UpdateDomicileCommandHandler(ISpectateurRepository spectateurs, ICurrentUserService user, IMapper mapper)
        : IRequestHandler<UpdateDomicileCommand, SpectateurDto>
    {
        public async Task<SpectateurDto> Handle(UpdateDomicileCommand request, CancellationToken ct)
        {
            var spectateur = user.UserId == null ? null : await spectateurs.GetByUserIdAsync(user.UserId);
            if (spectateur == null) throw new NotFoundException("Aucune fiche spectateur pour ce compte.");

            var dto = request.Data;
            await spectateurs.UpdateDomicileAsync(spectateur.Id, dto.Adresse?.Trim(), dto.Latitude, dto.Longitude);

            var maj = await spectateurs.GetByUserIdAsync(user.UserId!);
            return mapper.Map<SpectateurDto>(maj);
        }
    }
}
