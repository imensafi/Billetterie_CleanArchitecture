using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class SpectateurDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Prenom { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Telephone { get; set; }
        public string? DomicileAdresse { get; set; }
        public double? DomicileLatitude { get; set; }
        public double? DomicileLongitude { get; set; }
    }

    // Enregistre le domicile du spectateur (coordonnées GPS) pour trouver le point de vente le plus proche
    public class DomicileDto
    {
        [StringLength(200)]
        public string? Adresse { get; set; }

        [Range(-90, 90, ErrorMessage = "La latitude doit être comprise entre -90 et 90.")]
        public double Latitude { get; set; }

        [Range(-180, 180, ErrorMessage = "La longitude doit être comprise entre -180 et 180.")]
        public double Longitude { get; set; }
    }
}
