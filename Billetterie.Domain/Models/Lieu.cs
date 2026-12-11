using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    public class Lieu
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Adresse { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Ville { get; set; } = string.Empty;

        public int Capacite { get; set; }

        public virtual ICollection<Evenement> Evenements { get; set; } = new List<Evenement>();
    }
}
