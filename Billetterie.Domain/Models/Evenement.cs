using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    public class Evenement
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Titre { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        public DateTime DateDebut { get; set; }

        public DateTime DateFin { get; set; }

        public int LieuId { get; set; }

        public virtual Lieu? Lieu { get; set; }

        // Artiste (facultatif) : sa photo illustre l'événement
        public int? ArtisteId { get; set; }

        public virtual Artiste? Artiste { get; set; }

        public virtual ICollection<TypeBillet> TypesBillets { get; set; } = new List<TypeBillet>();
    }
}