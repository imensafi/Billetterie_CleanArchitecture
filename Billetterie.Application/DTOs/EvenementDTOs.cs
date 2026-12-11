using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class EvenementDto
    {
        public int Id { get; set; }
        public string Titre { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime DateDebut { get; set; }
        public DateTime DateFin { get; set; }
        public int LieuId { get; set; }
        public string? LieuNom { get; set; }
        public string? Ville { get; set; }
        public int? ArtisteId { get; set; }
        public string? ArtisteNom { get; set; }
        // Photo de l'artiste (chemin relatif à l'API), si l'événement a un artiste avec photo
        public string? ImageUrl { get; set; }
        // Tarif le plus bas et disponibilité (évite au front d'appeler le détail de chaque événement)
        public decimal? PrixMin { get; set; }
        public bool EstComplet { get; set; }
    }

    public class EvenementDetailDto : EvenementDto
    {
        public List<TypeBilletDto> TypesBillets { get; set; } = new();
    }

    // Utilisé pour POST et PUT
    public class EvenementCreateDto : IValidatableObject
    {
        [Required(ErrorMessage = "Le titre est obligatoire.")]
        [StringLength(150)]
        public string Titre { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        public DateTime DateDebut { get; set; }

        public DateTime DateFin { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Le lieu est obligatoire.")]
        public int LieuId { get; set; }

        // Facultatif : artiste dont la photo illustre l'événement
        public int? ArtisteId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DateFin <= DateDebut)
            {
                yield return new ValidationResult(
                    "La date de fin doit être postérieure à la date de début.",
                    new[] { nameof(DateFin) });
            }
        }
    }
}