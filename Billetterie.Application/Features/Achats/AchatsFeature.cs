using AutoMapper;
using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using MediatR;

namespace Billetterie.Application.Features.Achats
{
    // ---- Queries ----
    public record GetAchatByIdQuery(int Id) : IRequest<AchatDto>;
    public record GetMesAchatsQuery(int Page, int PageSize) : IRequest<PagedResult<AchatDto>>;
    public record GetAllAchatsQuery(int Page, int PageSize) : IRequest<PagedResult<AchatDto>>;
    public record GetQrCodeAchatQuery(int Id) : IRequest<byte[]>;

    // ---- Commands ----
    public record AcheterBilletsCommand(AchatCreateDto Data) : IRequest<AchatDto>;
    public record AnnulerAchatCommand(int Id) : IRequest;
    public record ConfirmerPaiementCommand(string Code) : IRequest<AchatDto>;   // agent du point de vente
    public record ScannerBilletCommand(string Code) : IRequest<AchatDto>;       // contrôle à l'entréea

    // Fiche spectateur de l'utilisateur connecté (déduite du token)
    internal static class SpectateurCourant
    {
        public static async Task<Spectateur?> GetAsync(ICurrentUserService user, ISpectateurRepository spectateurs)
        {
            return user.UserId == null ? null : await spectateurs.GetByUserIdAsync(user.UserId);
        }

        public static async Task<bool> PeutAccederAsync(
            Achat achat, ICurrentUserService user, ISpectateurRepository spectateurs)
        {
            if (user.IsAdmin) return true;
            var spectateur = await GetAsync(user, spectateurs);
            return spectateur != null && achat.SpectateurId == spectateur.Id;
        }
    }

    // Backlog 4 + 5 : acheter (paiement en ligne) ou réserver (paiement au point de vente) ;
    // refusé (409) si le stock est épuisé ou insuffisant
    public class AcheterBilletsCommandHandler(
        IAchatRepository achats, ITypeBilletRepository typesBillets, ISpectateurRepository spectateurs,
        IPointVenteRepository pointsVente, ICurrentUserService user, IMapper mapper)
        : IRequestHandler<AcheterBilletsCommand, AchatDto>
    {
        public async Task<AchatDto> Handle(AcheterBilletsCommand request, CancellationToken ct)
        {
            var dto = request.Data;

            var spectateur = await SpectateurCourant.GetAsync(user, spectateurs)
                ?? throw new BusinessRuleException("Aucune fiche spectateur n'est associée à ce compte.");

            var typeBillet = await typesBillets.GetWithEvenementAsync(dto.TypeBilletId)
                ?? throw new ValidationFailedException(nameof(dto.TypeBilletId), "Le type de billet indiqué n'existe pas.");

            var maintenant = DateTime.Now;
            if (typeBillet.Evenement!.DateDebut <= maintenant)
                throw new BusinessRuleException("Cet événement a déjà commencé : la vente est fermée.");

            int? pointDeVenteId = null;
            DateTime? expireLe = null;

            if (dto.ModePaiement == ModePaiement.PointDeVente)
            {
                // Réservation : le spectateur paiera sur place, dans le point de vente choisi
                if (dto.PointDeVenteId == null)
                    throw new ValidationFailedException(nameof(dto.PointDeVenteId), "Choisissez un point de vente pour réserver.");

                if (await pointsVente.GetByIdAsync(dto.PointDeVenteId.Value) == null)
                    throw new ValidationFailedException(nameof(dto.PointDeVenteId), "Le point de vente indiqué n'existe pas.");

                var limiteEvenement = typeBillet.Evenement.DateDebut.AddHours(-ReservationRules.MargeAvantEvenementHeures);
                var limiteDelai = maintenant.AddHours(ReservationRules.DelaiPaiementHeures);
                expireLe = limiteDelai < limiteEvenement ? limiteDelai : limiteEvenement;

                if (expireLe < maintenant.AddHours(ReservationRules.DelaiMinimumHeures))
                    throw new BusinessRuleException("Trop tard pour réserver en point de vente : choisissez un paiement en ligne.");

                pointDeVenteId = dto.PointDeVenteId;
            }

            // Décrément du stock + création de l'achat dans une transaction (voir AchatRepository)
            var achat = await achats.CreerAsync(
                dto.TypeBilletId, spectateur.Id, dto.Quantite, dto.ModePaiement, pointDeVenteId, expireLe);

            if (achat == null)
            {
                var restant = (await typesBillets.GetWithEvenementAsync(dto.TypeBilletId))?.QuantiteRestante ?? 0;
                throw new ConflictException(restant == 0
                    ? "Stock épuisé pour ce type de billet."
                    : $"Stock insuffisant : {restant} billet(s) restant(s).");
            }

            var complet = await achats.GetByIdAsync(achat.Id);
            return mapper.Map<AchatDto>(complet);
        }
    }

    // Backlog 6 : annuler un achat ou une réservation et remettre les billets en vente
    public class AnnulerAchatCommandHandler(
        IAchatRepository achats, ISpectateurRepository spectateurs, ICurrentUserService user)
        : IRequestHandler<AnnulerAchatCommand>
    {
        public async Task Handle(AnnulerAchatCommand request, CancellationToken ct)
        {
            var achat = await achats.GetByIdAsync(request.Id) ?? throw new NotFoundException();

            if (!await SpectateurCourant.PeutAccederAsync(achat, user, spectateurs))
                throw new ForbiddenException("Cet achat ne vous appartient pas.");

            if (achat.Statut == StatutAchat.Annule)
                throw new ConflictException("Cet achat est déjà annulé.");

            if (achat.Statut == StatutAchat.Utilise)
                throw new BusinessRuleException("Ce billet a déjà été utilisé : annulation impossible.");

            if (achat.TypeBillet!.Evenement!.DateDebut <= DateTime.Now)
                throw new BusinessRuleException("Annulation impossible : l'événement a déjà commencé.");

            if (!await achats.AnnulerAsync(request.Id))
                throw new ConflictException("Cet achat ne peut plus être annulé.");
        }
    }

    // QR code du billet (PNG). Pour une réservation, il sert à payer au point de vente.
    public class GetQrCodeAchatQueryHandler(
        IAchatRepository achats, ISpectateurRepository spectateurs, ICurrentUserService user, IQrCodeService qr)
        : IRequestHandler<GetQrCodeAchatQuery, byte[]>
    {
        public async Task<byte[]> Handle(GetQrCodeAchatQuery request, CancellationToken ct)
        {
            var achat = await achats.GetByIdAsync(request.Id) ?? throw new NotFoundException();

            if (!await SpectateurCourant.PeutAccederAsync(achat, user, spectateurs))
                throw new ForbiddenException("Cet achat ne vous appartient pas.");

            if (achat.Statut == StatutAchat.Annule)
                throw new ConflictException("Ce billet est annulé : il n'a plus de QR code.");

            var code = achat.CodeBillet;
            if (string.IsNullOrEmpty(code))
            {
                // Ancien achat créé avant l'ajout des QR codes : on lui attribue un code maintenant
                code = CodeBilletGenerator.Generer();
                if (!await achats.AssignerCodeAsync(achat.Id, code))
                {
                    var recharge = await achats.GetByIdAsync(achat.Id);
                    code = recharge?.CodeBillet ?? throw new ConflictException("Impossible de générer le code du billet.");
                }
            }

            return qr.GenererPng(CodeBilletGenerator.PrefixeQr + code);
        }
    }

    // L'agent du point de vente scanne le QR de la réservation et encaisse : Reserve -> Confirme
    public class ConfirmerPaiementCommandHandler(IAchatRepository achats, IMapper mapper)
        : IRequestHandler<ConfirmerPaiementCommand, AchatDto>
    {
        public async Task<AchatDto> Handle(ConfirmerPaiementCommand request, CancellationToken ct)
        {
            var code = CodeBilletGenerator.Normaliser(request.Code);
            var achat = await achats.GetByCodeAsync(code) ?? throw new NotFoundException("Billet introuvable pour ce code.");

            if (achat.Statut == StatutAchat.Annule)
                throw new ConflictException("Cette réservation est annulée ou a expiré.");

            if (achat.Statut != StatutAchat.Reserve)
                throw new ConflictException("Cet achat est déjà payé.");

            if (achat.ReservationExpireLe != null && achat.ReservationExpireLe < DateTime.Now)
                throw new ConflictException("Cette réservation a expiré.");

            var reference = CodeBilletGenerator.GenererReference("PDV");
            if (!await achats.ConfirmerPaiementAsync(achat.Id, reference, DateTime.Now))
                throw new ConflictException("Cette réservation n'est plus en attente de paiement.");

            return mapper.Map<AchatDto>(await achats.GetByIdAsync(achat.Id));
        }
    }

    // Contrôle à l'entrée : le QR d'un billet payé est accepté une seule fois (Confirme -> Utilise)
    public class ScannerBilletCommandHandler(IAchatRepository achats, IMapper mapper)
        : IRequestHandler<ScannerBilletCommand, AchatDto>
    {
        public async Task<AchatDto> Handle(ScannerBilletCommand request, CancellationToken ct)
        {
            var code = CodeBilletGenerator.Normaliser(request.Code);
            var achat = await achats.GetByCodeAsync(code) ?? throw new NotFoundException("Billet introuvable pour ce code.");

            switch (achat.Statut)
            {
                case StatutAchat.Annule:
                    throw new ConflictException("Billet annulé : entrée refusée.");
                case StatutAchat.Reserve:
                    throw new BusinessRuleException("Billet non payé : le paiement doit être effectué au point de vente.");
                case StatutAchat.Utilise:
                    throw new ConflictException("Billet déjà utilisé : entrée refusée.");
            }

            if (!await achats.MarquerUtiliseAsync(achat.Id))
                throw new ConflictException("Billet déjà utilisé : entrée refusée.");

            return mapper.Map<AchatDto>(await achats.GetByIdAsync(achat.Id));
        }
    }

    public class GetAchatByIdQueryHandler(
        IAchatRepository achats, ISpectateurRepository spectateurs, ICurrentUserService user, IMapper mapper)
        : IRequestHandler<GetAchatByIdQuery, AchatDto>
    {
        public async Task<AchatDto> Handle(GetAchatByIdQuery request, CancellationToken ct)
        {
            var achat = await achats.GetByIdAsync(request.Id) ?? throw new NotFoundException();

            if (!await SpectateurCourant.PeutAccederAsync(achat, user, spectateurs))
                throw new ForbiddenException("Cet achat ne vous appartient pas.");

            return mapper.Map<AchatDto>(achat);
        }
    }

    // Backlog 7 : billets achetés par le spectateur connecté
    public class GetMesAchatsQueryHandler(
        IAchatRepository achats, ISpectateurRepository spectateurs, ICurrentUserService user, IMapper mapper)
        : IRequestHandler<GetMesAchatsQuery, PagedResult<AchatDto>>
    {
        public async Task<PagedResult<AchatDto>> Handle(GetMesAchatsQuery request, CancellationToken ct)
        {
            var spectateur = await SpectateurCourant.GetAsync(user, spectateurs);
            if (spectateur == null)
                return new PagedResult<AchatDto> { Page = 1, PageSize = request.PageSize, TotalCount = 0 };

            var result = await achats.GetBySpectateurAsync(spectateur.Id, request.Page, request.PageSize);
            return result.ConvertItems<AchatDto>(items => mapper.Map<List<AchatDto>>(items));
        }
    }

    public class GetAllAchatsQueryHandler(IAchatRepository achats, IMapper mapper)
        : IRequestHandler<GetAllAchatsQuery, PagedResult<AchatDto>>
    {
        public async Task<PagedResult<AchatDto>> Handle(GetAllAchatsQuery request, CancellationToken ct)
        {
            var result = await achats.GetAllAsync(request.Page, request.PageSize);
            return result.ConvertItems<AchatDto>(items => mapper.Map<List<AchatDto>>(items));
        }
    }
}
