using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    public class Spectateur
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Nom { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Prenom { get; set; } = string.Empty;

        [Required, StringLength(150), EmailAddress]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Telephone { get; set; }

        // Lien vers le compte Identity (renseigné à l'étape 4)
        public string? UserId { get; set; }

        // Domicile (facultatif) : sert à trouver le point de vente le plus proche
        [StringLength(200)]
        public string? DomicileAdresse { get; set; }

        public double? DomicileLatitude { get; set; }

        public double? DomicileLongitude { get; set; }

        public virtual ICollection<Achat> Achats { get; set; } = new List<Achat>();
    }
}
