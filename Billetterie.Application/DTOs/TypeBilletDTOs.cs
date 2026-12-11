using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class TypeBilletDto
    {
        public int Id { get; set; }
        public string Libelle { get; set; } = string.Empty;
        public decimal Tarif { get; set; }
        public int QuantiteTotale { get; set; }
        public int QuantiteRestante { get; set; }
        public int EvenementId { get; set; }
    }

    public class TypeBilletCreateDto
    {
        [Required(ErrorMessage = "Le libellé est obligatoire.")]
        [StringLength(50)]
        public string Libelle { get; set; } = string.Empty;

        [Range(0, 1000000, ErrorMessage = "Le tarif doit être positif.")]
        public decimal Tarif { get; set; }

        [Range(1, 1000000, ErrorMessage = "La quantité doit être comprise entre 1 et 1 000 000.")]
        public int QuantiteTotale { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "L'événement est obligatoire.")]
        public int EvenementId { get; set; }
    }

    // Pour PUT : l'événement d'un type de billet ne change pas
    public class TypeBilletUpdateDto
    {
        [Required(ErrorMessage = "Le libellé est obligatoire.")]
        [StringLength(50)]
        public string Libelle { get; set; } = string.Empty;

        [Range(0, 1000000, ErrorMessage = "Le tarif doit être positif.")]
        public decimal Tarif { get; set; }

        [Range(1, 1000000, ErrorMessage = "La quantité doit être comprise entre 1 et 1 000 000.")]
        public int QuantiteTotale { get; set; }
    }
}
