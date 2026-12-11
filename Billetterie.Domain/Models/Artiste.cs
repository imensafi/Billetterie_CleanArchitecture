using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    public class Artiste
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Nom { get; set; } = string.Empty;

        // Chemin de la photo envoyée depuis l'application (ex. /uploads/abc123.jpg)
        [StringLength(300)]
        public string? ImageUrl { get; set; }

        public virtual ICollection<Evenement> Evenements { get; set; } = new List<Evenement>();
    }
}