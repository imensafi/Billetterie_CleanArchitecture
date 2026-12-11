using AutoMapper;
using Billetterie.Domain.Models;

namespace Billetterie.Application.DTOs
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // ---------- Lieu ----------
            CreateMap<Lieu, LieuDto>();
            CreateMap<LieuCreateDto, Lieu>();

            // ---------- Artiste ----------
            CreateMap<Artiste, ArtisteDto>();
            CreateMap<ArtisteCreateDto, Artiste>();

            // ---------- Type de billet ----------
            CreateMap<TypeBillet, TypeBilletDto>();
            CreateMap<TypeBilletCreateDto, TypeBillet>()
                .ForMember(d => d.QuantiteRestante, o => o.MapFrom(s => s.QuantiteTotale));
            CreateMap<TypeBilletUpdateDto, TypeBillet>()
                .ForMember(d => d.QuantiteRestante, o => o.Ignore()); // Recalculé dans le contrôleur

            // ---------- Événement ----------
            CreateMap<Evenement, EvenementDto>()
                .ForMember(d => d.LieuNom, o => o.MapFrom(s => s.Lieu != null ? s.Lieu.Nom : null))
                .ForMember(d => d.Ville, o => o.MapFrom(s => s.Lieu != null ? s.Lieu.Ville : null))
                .ForMember(d => d.ArtisteNom, o => o.MapFrom(s => s.Artiste != null ? s.Artiste.Nom : null))
                .ForMember(d => d.ImageUrl, o => o.MapFrom(s => s.Artiste != null ? s.Artiste.ImageUrl : null))
                .ForMember(d => d.PrixMin, o => o.MapFrom(s => s.TypesBillets.Count > 0 ? s.TypesBillets.Min(t => t.Tarif) : (decimal?)null))
                .ForMember(d => d.EstComplet, o => o.MapFrom(s => s.TypesBillets.Count > 0 && s.TypesBillets.All(t => t.QuantiteRestante == 0)));

            CreateMap<Evenement, EvenementDetailDto>()
                .IncludeBase<Evenement, EvenementDto>();

            CreateMap<EvenementCreateDto, Evenement>();

            // ---------- Achat (C'EST ICI QUE TOUT SE JOUE POUR TON FRONT) ----------
            CreateMap<Achat, AchatDto>()
                // 1. Conversion des Enums en String (pour que le Front lise "Reserve", "Confirme", etc.)
                .ForMember(d => d.Statut, o => o.MapFrom(s => s.Statut.ToString()))
                .ForMember(d => d.ModePaiement, o => o.MapFrom(s => s.ModePaiement.ToString()))

                // 2. Informations sur le billet et l'événement
                .ForMember(d => d.TypeBilletLibelle,
                    o => o.MapFrom(s => s.TypeBillet != null ? s.TypeBillet.Libelle : string.Empty))
                .ForMember(d => d.EvenementId,
                    o => o.MapFrom(s => s.TypeBillet != null ? s.TypeBillet.EvenementId : 0))
                .ForMember(d => d.EvenementTitre,
                    o => o.MapFrom(s => s.TypeBillet != null && s.TypeBillet.Evenement != null
                        ? s.TypeBillet.Evenement.Titre
                        : string.Empty))

                // 3. Image de l'événement (récupérée via l'artiste comme dans ton code)
                .ForMember(d => d.ImageUrl,
                    o => o.MapFrom(s => s.TypeBillet != null && s.TypeBillet.Evenement != null && s.TypeBillet.Evenement.Artiste != null
                        ? s.TypeBillet.Evenement.Artiste.ImageUrl
                        : null))

                // 4. Informations sur le point de vente (pour le reçu orange)
                .ForMember(d => d.PointDeVenteNom,
                    o => o.MapFrom(s => s.PointDeVente != null ? s.PointDeVente.Nom : null))
                .ForMember(d => d.PointDeVenteAdresse,
                    o => o.MapFrom(s => s.PointDeVente != null ? s.PointDeVente.Adresse + ", " + s.PointDeVente.Ville : null));

            // ---------- Point de vente ----------
            CreateMap<PointDeVente, PointVenteDto>();
            CreateMap<PointVenteCreateDto, PointDeVente>();

            // ---------- Spectateur (profil + domicile) ----------
            CreateMap<Spectateur, SpectateurDto>();
        }
    }
}