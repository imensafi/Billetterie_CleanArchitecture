using System.ComponentModel.DataAnnotations;

namespace Billetterie.Application.DTOs
{
    public class ArtisteDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
    }

    // Utilisé pour POST et PUT
    public class ArtisteCreateDto
    {
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(120)]
        public string Nom { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ImageUrl { get; set; }
    }

    public class UploadResultDto
    {
        public string Url { get; set; } = string.Empty;
    }
}