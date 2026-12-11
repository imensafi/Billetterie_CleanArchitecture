namespace Billetterie.Domain.Models
{
    public enum StatutAchat
    {
        Confirme,   // payé : le billet (QR code) est valable
        Annule,
        Reserve,    // réservé : à payer au point de vente avant l'expiration
        Utilise     // QR code scanné à l'entrée
    }

    // Mode de paiement choisi à l'achat (paiement en ligne SIMULÉ : aucun vrai débit)
    public enum ModePaiement
    {
        CarteBancaire,       // en ligne
        PortefeuilleMobile,  // en ligne
        PointDeVente         // réservation en ligne, paiement sur place
    }

    public class Achat
    {
        public int Id { get; set; }

        public DateTime DateAchat { get; set; }

        public int Quantite { get; set; }

        public decimal MontantTotal { get; set; }

        public StatutAchat Statut { get; set; } = StatutAchat.Confirme;

        public ModePaiement ModePaiement { get; set; } = ModePaiement.CarteBancaire;

        // Code unique encodé dans le QR code du billet
        public string? CodeBillet { get; set; }

        public string? ReferencePaiement { get; set; }

        public DateTime? DatePaiement { get; set; }

        // Pour une réservation en point de vente : date limite de paiement
        public DateTime? ReservationExpireLe { get; set; }

        public int? PointDeVenteId { get; set; }

        public virtual PointDeVente? PointDeVente { get; set; }

        public int TypeBilletId { get; set; }

        public virtual TypeBillet? TypeBillet { get; set; }

        public int SpectateurId { get; set; }

        public virtual Spectateur? Spectateur { get; set; }
    }
}
