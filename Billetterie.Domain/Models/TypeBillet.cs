using System.ComponentModel.DataAnnotations;

namespace Billetterie.Domain.Models
{
    public class TypeBillet
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Libelle { get; set; } = string.Empty;

        public decimal Tarif { get; set; }

        public int QuantiteTotale { get; set; }

        public int QuantiteRestante { get; set; }

        public int EvenementId { get; set; }

        public virtual Evenement? Evenement { get; set; }
        
        public virtual ICollection<Achat> Achats { get; set; } = new List<Achat>();
    }
}
