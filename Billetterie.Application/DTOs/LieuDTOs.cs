using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class LieuDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Adresse { get; set; } = string.Empty;
        public string Ville { get; set; } = string.Empty;
        public int Capacite { get; set; }
    }

    // Utilisé pour POST et PUT
    public class LieuCreateDto
    {
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'adresse est obligatoire.")]
        [StringLength(200)]
        public string Adresse { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ville est obligatoire.")]
        [StringLength(100)]
        public string Ville { get; set; } = string.Empty;

        [Range(1, 1000000, ErrorMessage = "La capacité doit être comprise entre 1 et 1 000 000.")]
        public int Capacite { get; set; }
    }
}
