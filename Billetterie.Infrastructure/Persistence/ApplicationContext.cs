using Billetterie.Domain.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Persistence
{
    public class ApplicationContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationContext(DbContextOptions<ApplicationContext> options)
            : base(options)
        {
        }

        public DbSet<Lieu> Lieux { get; set; }
        public DbSet<Artiste> Artistes { get; set; }
        public DbSet<Evenement> Evenements { get; set; }
        public DbSet<TypeBillet> TypesBillets { get; set; }
        public DbSet<Spectateur> Spectateurs { get; set; }
        public DbSet<Achat> Achats { get; set; }
        public DbSet<PointDeVente> PointsVente { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Pas de suppression en cascade : on protège l'historique des achats
            modelBuilder.Entity<Evenement>(entity =>
            {
                entity.HasOne(e => e.Lieu)
                    .WithMany(l => l.Evenements)
                    .HasForeignKey(e => e.LieuId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Artiste)
                    .WithMany(a => a.Evenements)
                    .HasForeignKey(e => e.ArtisteId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TypeBillet>(entity =>
            {
                entity.HasOne(t => t.Evenement)
                    .WithMany(e => e.TypesBillets)
                    .HasForeignKey(t => t.EvenementId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(t => t.Tarif).HasPrecision(18, 2);

                // Le stock ne peut jamais être négatif ni dépasser la quantité totale
                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_TypeBillet_QuantiteRestante",
                    "[QuantiteRestante] >= 0 AND [QuantiteRestante] <= [QuantiteTotale]"));
            });

            modelBuilder.Entity<Achat>(entity =>
            {
                entity.HasOne(a => a.TypeBillet)
                    .WithMany(t => t.Achats)
                    .HasForeignKey(a => a.TypeBilletId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Spectateur)
                    .WithMany(s => s.Achats)
                    .HasForeignKey(a => a.SpectateurId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(a => a.MontantTotal).HasPrecision(18, 2);
                entity.Property(a => a.Statut).HasConversion<string>().HasMaxLength(20);
                entity.Property(a => a.ModePaiement).HasConversion<string>().HasMaxLength(30).HasDefaultValue(ModePaiement.CarteBancaire);

                entity.Property(a => a.CodeBillet).HasMaxLength(30);
                entity.Property(a => a.ReferencePaiement).HasMaxLength(30);

                // Le code du QR code est unique (index filtré : les anciens achats sans code sont autorisés)
                entity.HasIndex(a => a.CodeBillet).IsUnique();

                // Réservation : point de vente choisi (facultatif)
                entity.HasOne(a => a.PointDeVente)
                    .WithMany(p => p.Achats)
                    .HasForeignKey(a => a.PointDeVenteId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Spectateur>()
                .HasIndex(s => s.Email)
                .IsUnique();
        }
    }
}