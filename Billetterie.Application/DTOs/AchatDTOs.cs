using System.ComponentModel.DataAnnotations;
using Billetterie.Domain.Models;

namespace Billetterie.Application.DTOs
{
    public class AchatCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Le type de billet est obligatoire.")]
        public int TypeBilletId { get; set; }

        [Range(1, 100, ErrorMessage = "La quantité doit être comprise entre 1 et 100.")]
        public int Quantite { get; set; }

        // CarteBancaire / PortefeuilleMobile : paiement en ligne (simulé) ; PointDeVente : réservation, paiement sur place
        [EnumDataType(typeof(ModePaiement), ErrorMessage = "Mode de paiement invalide.")]
        public ModePaiement ModePaiement { get; set; } = ModePaiement.CarteBancaire;

        // Obligatoire quand ModePaiement = PointDeVente
        public int? PointDeVenteId { get; set; }
    }

    // Contenu scanné d'un QR code (avec ou sans le préfixe BILLETTERIE:)
    public class QrScanDto
    {
        [Required(ErrorMessage = "Le code est obligatoire.")]
        [StringLength(100)]
        public string Code { get; set; } = string.Empty;
    }

    public class AchatDto
    {
        public int Id { get; set; }
        public DateTime DateAchat { get; set; }
        public int Quantite { get; set; }
        public decimal MontantTotal { get; set; }
        public StatutAchat Statut { get; set; }
        public ModePaiement ModePaiement { get; set; }

        // Contenu du QR code : image PNG via GET /api/achats/{id}/qrcode
        public string? CodeBillet { get; set; }
        public string? ReferencePaiement { get; set; }
        public DateTime? DatePaiement { get; set; }

        // Réservation en point de vente
        public DateTime? ReservationExpireLe { get; set; }
        public int? PointDeVenteId { get; set; }
        public string? PointDeVenteNom { get; set; }
        public string? PointDeVenteAdresse { get; set; }

        public int TypeBilletId { get; set; }
        public string TypeBilletLibelle { get; set; } = string.Empty;
        public int EvenementId { get; set; }
        public string EvenementTitre { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
    }

    public class StatistiquesEvenementDto
    {
        public int EvenementId { get; set; }
        public string Titre { get; set; } = string.Empty;
        public decimal Recettes { get; set; }
        public int BilletsVendus { get; set; }
        public int QuantiteTotale { get; set; }
        public decimal TauxRemplissage { get; set; }
        public string? ImageUrl { get; set; }
    }
}
