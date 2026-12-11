using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    // Guichet où le spectateur peut retirer / payer sa réservation
    public class PointDeVente
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Nom { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Adresse { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Ville { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        [StringLength(20)]
        public string? Telephone { get; set; }

        [StringLength(120)]
        public string? Horaires { get; set; }

        public virtual ICollection<Achat> Achats { get; set; } = new List<Achat>();
    }
}
