using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class PointVenteDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Adresse { get; set; } = string.Empty;
        public string Ville { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? Telephone { get; set; }
        public string? Horaires { get; set; }
    }

    // Point de vente + distance depuis la position (ou le domicile) du spectateur
    public class PointVenteProcheDto : PointVenteDto
    {
        public double DistanceKm { get; set; }
    }

    // Utilisé pour POST et PUT
    public class PointVenteCreateDto
    {
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(120)]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'adresse est obligatoire.")]
        [StringLength(200)]
        public string Adresse { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ville est obligatoire.")]
        [StringLength(100)]
        public string Ville { get; set; } = string.Empty;

        [Range(-90, 90, ErrorMessage = "La latitude doit être comprise entre -90 et 90.")]
        public double Latitude { get; set; }

        [Range(-180, 180, ErrorMessage = "La longitude doit être comprise entre -180 et 180.")]
        public double Longitude { get; set; }

        [StringLength(20)]
        public string? Telephone { get; set; }

        [StringLength(120)]
        public string? Horaires { get; set; }
    }
}
