using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Billetterie.Application.Common;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Infrastructure.Persistence
{
    /// <summary>
    /// Données de démonstration : lieux, artistes, événements, types de billets, spectateurs et achats.
    /// À appeler APRÈS IdentitySeeder (les rôles doivent exister). Ne fait rien si des lieux existent déjà.
    /// </summary>
    public static class DataSeeder
    {
        public const string DemoEmail = "spectateur@billetterie.com";
        public const string DemoPassword = "Spectateur@12345";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();

            await SeedPointsVenteAsync(db);

            if (await db.Lieux.AnyAsync()) return;

            // ---- Lieux (capacité >= 392 : la somme des billets d'un événement en dépend) ----
            var accor = new Lieu { Nom = "Accor Arena", Adresse = "8 Bd de Bercy", Ville = "Paris", Capacite = 20300 };
            var chatelet = new Lieu { Nom = "Théâtre du Châtelet", Adresse = "1 Pl. du Châtelet", Ville = "Paris", Capacite = 2500 };
            var groupama = new Lieu { Nom = "Groupama Stadium", Adresse = "10 Av. Simone Veil", Ville = "Lyon", Capacite = 59186 };
            var palais = new Lieu { Nom = "Palais des Congrès", Adresse = "2 Pl. de la Porte Maillot", Ville = "Paris", Capacite = 3700 };
            var morning = new Lieu { Nom = "New Morning", Adresse = "7-9 Rue des Petites Écuries", Ville = "Paris", Capacite = 450 };
            var opera = new Lieu { Nom = "Opéra de Bordeaux", Adresse = "Pl. de la Comédie", Ville = "Bordeaux", Capacite = 1114 };
            db.Lieux.AddRange(accor, chatelet, groupama, palais, morning, opera);

            // ---- Artistes (photos copiées dans wwwroot/uploads) ----
            Artiste A(string nom, string image) => new() { Nom = nom, ImageUrl = $"/uploads/seed-{image}.png" };
            var nebula = A("Nébula", "concert");
            var compagnie = A("Compagnie des Arts Vivants", "theatre");
            var ol = A("Olympique Lyonnais", "sport");
            var techwave = A("TechWave Events", "conference");
            var quartet = A("Quartet Moreau", "jazz");
            var ffT = A("Fédération Française de Tennis", "tennis");
            var onb = A("Opéra National de Bordeaux", "opera");
            db.Artistes.AddRange(nebula, compagnie, ol, techwave, quartet, ffT, onb);

            // ---- Événements (dates relatives à aujourd'hui) + 3 types de billets chacun ----
            var today = DateTime.Today;
            var e1 = CreerEvenement("Nébula — Tournée Électro", "Un show audiovisuel immersif : lumières, lasers et scénographie 360°.",
                today.AddDays(21).AddHours(20), 4, accor, nebula, 49m, 0.78);
            var e2 = CreerEvenement("Le Misanthrope — Nouvelle mise en scène", "Le classique de Molière revisité avec audace.",
                today.AddDays(14).AddHours(19).AddMinutes(30), 2.5, chatelet, compagnie, 32m, 0.62);
            var e3 = CreerEvenement("OL vs PSG — Ligue 1", "Le choc de la saison au Groupama Stadium.",
                today.AddDays(35).AddHours(21), 2, groupama, ol, 39m, 0.88);
            var e4 = CreerEvenement("Future Tech Summit", "IA, cloud et produits : la journée des bâtisseurs.",
                today.AddDays(60).AddHours(9), 9, palais, techwave, 89m, 0.45);
            var e5 = CreerEvenement("Nuit du Jazz — Quartet Moreau", "Un set intimiste dans le club mythique parisien.",
                today.AddDays(7).AddHours(21), 3, morning, quartet, 28m, 0.90);
            var e6 = CreerEvenement("Open de Paris — Demi-finales", "Les meilleurs joueurs mondiaux en indoor.",
                today.AddDays(-3).AddHours(14), 6, accor, ffT, 55m, 0);
            var e7 = CreerEvenement("La Traviata — Verdi", "L'opéra culte dans l'écrin du Grand-Théâtre.",
                today.AddDays(75).AddHours(20), 3.5, opera, onb, 45m, 0.70);
            db.Evenements.AddRange(e1, e2, e3, e4, e5, e6, e7);

            // ---- Spectateurs : un compte de démo + quelques fiches pour les ventes ----
            var demo = await EnsureDemoSpectateurAsync(db, users);
            var camille = new Spectateur { Prenom = "Camille", Nom = "Laurent", Email = "camille.laurent@exemple.com" };
            var hugo = new Spectateur { Prenom = "Hugo", Nom = "Martin", Email = "hugo.martin@exemple.com" };
            var lea = new Spectateur { Prenom = "Léa", Nom = "Dubois", Email = "lea.dubois@exemple.com" };
            var nathan = new Spectateur { Prenom = "Nathan", Nom = "Petit", Email = "nathan.petit@exemple.com" };
            var ines = new Spectateur { Prenom = "Inès", Nom = "Moreau", Email = "ines.moreau@exemple.com" };
            db.Spectateurs.AddRange(camille, hugo, lea, nathan, ines);

            var pointVente = await db.PointsVente.FirstAsync(p => p.Nom.Contains("Châtelet"));

            // ---- Achats (le stock restant est décrémenté, sauf pour les achats annulés) ----
            var achats = new List<Achat>
            {
                Acheter(e1, "VIP", demo, 2, 29),
                Acheter(e4, "Standard", demo, 1, 13),
                Acheter(e6, "Premium", demo, 2, 49),
                Acheter(e3, "Standard", camille, 4, 0.1),
                Acheter(e1, "Premium", hugo, 2, 0.2),
                Acheter(e2, "Standard", lea, 2, 0.6),
                Acheter(e5, "VIP", nathan, 1, 0.8, StatutAchat.Annule),
                Acheter(e7, "Premium", ines, 3, 0.9),
                Acheter(e4, "VIP", camille, 1, 1.1),
                // Réservation du compte démo : à payer au point de vente (Paris Châtelet) dans les 40 h
                Acheter(e2, "Premium", demo, 2, 0.05, StatutAchat.Reserve, pointVente),
            };
            db.Achats.AddRange(achats);

            // Open de Paris : complet
            foreach (var t in e6.TypesBillets) t.QuantiteRestante = 0;

            await db.SaveChangesAsync();
        }

        private static async Task<Spectateur> EnsureDemoSpectateurAsync(ApplicationContext db, UserManager<ApplicationUser> users)
        {
            var user = await users.FindByEmailAsync(DemoEmail);
            if (user == null)
            {
                user = new ApplicationUser { UserName = DemoEmail, Email = DemoEmail, EmailConfirmed = true, Nom = "Spectateur", Prenom = "Démo" };
                var result = await users.CreateAsync(user, DemoPassword);
                if (!result.Succeeded)
                    throw new InvalidOperationException("Création du compte démo impossible : " + string.Join(" ", result.Errors.Select(e => e.Description)));
                await users.AddToRoleAsync(user, AppRoles.Spectateur);
            }

            var spectateur = await db.Spectateurs.FirstOrDefaultAsync(s => s.UserId == user.Id || s.Email == DemoEmail);
            if (spectateur == null)
            {
                spectateur = new Spectateur { Prenom = "Démo", Nom = "Spectateur", Email = DemoEmail, UserId = user.Id };
                db.Spectateurs.Add(spectateur);
            }
            else if (spectateur.UserId == null)
            {
                spectateur.UserId = user.Id;
            }
            return spectateur;
        }

        // Crée un événement avec Standard (300) / Premium (80) / VIP (12) = 392 billets.
        // 'remplissage' = part déjà vendue (0 à 1).
        private static Evenement CreerEvenement(string titre, string description, DateTime debut, double dureeHeures,
            Lieu lieu, Artiste artiste, decimal tarifBase, double remplissage)
        {
            var e = new Evenement
            {
                Titre = titre,
                Description = description,
                DateDebut = debut,
                DateFin = debut.AddHours(dureeHeures),
                Lieu = lieu,
                Artiste = artiste
            };

            void Ajouter(string libelle, decimal tarif, int total)
            {
                var vendus = (int)Math.Round(total * remplissage);
                e.TypesBillets.Add(new TypeBillet
                {
                    Libelle = libelle,
                    Tarif = tarif,
                    QuantiteTotale = total,
                    QuantiteRestante = total - vendus,
                    Evenement = e
                });
            }

            Ajouter("Standard", tarifBase, 300);
            Ajouter("Premium", Math.Round(tarifBase * 1.8m, MidpointRounding.AwayFromZero), 80);
            Ajouter("VIP", Math.Round(tarifBase * 3.2m, MidpointRounding.AwayFromZero), 12);
            return e;
        }

        private static Achat Acheter(Evenement e, string libelle, Spectateur spectateur, int quantite,
            double ilYAJours, StatutAchat statut = StatutAchat.Confirme, PointDeVente? pointVente = null)
        {
            var type = e.TypesBillets.First(t => t.Libelle == libelle);
            if (statut != StatutAchat.Annule)
                type.QuantiteRestante = Math.Max(0, type.QuantiteRestante - quantite);

            var reserve = statut == StatutAchat.Reserve;
            var date = DateTime.Now.AddDays(-ilYAJours);

            return new Achat
            {
                TypeBillet = type,
                Spectateur = spectateur,
                Quantite = quantite,
                MontantTotal = type.Tarif * quantite,
                DateAchat = date,
                Statut = statut,
                ModePaiement = reserve ? ModePaiement.PointDeVente : ModePaiement.CarteBancaire,
                CodeBillet = CodeBilletGenerator.Generer(),
                ReferencePaiement = reserve ? null : CodeBilletGenerator.GenererReference("PAY"),
                DatePaiement = reserve ? null : date,
                PointDeVente = reserve ? pointVente : null,
                ReservationExpireLe = reserve ? DateTime.Now.AddHours(40) : null
            };
        }

        // Points de vente de démonstration (coordonnées GPS approximatives des centres-villes)
        private static async Task SeedPointsVenteAsync(ApplicationContext db)
        {
            if (await db.PointsVente.AnyAsync()) return;

            db.PointsVente.AddRange(
                new PointDeVente { Nom = "Point de vente Paris Châtelet", Adresse = "Centre Châtelet-Les Halles", Ville = "Paris", Latitude = 48.8606, Longitude = 2.3470, Telephone = "0140000001", Horaires = "10h-19h" },
                new PointDeVente { Nom = "Point de vente Paris Bercy", Adresse = "Quartier Bercy", Ville = "Paris", Latitude = 48.8396, Longitude = 2.3790, Telephone = "0140000002", Horaires = "10h-19h" },
                new PointDeVente { Nom = "Point de vente Paris Porte Maillot", Adresse = "Quartier Porte Maillot", Ville = "Paris", Latitude = 48.8780, Longitude = 2.2830, Telephone = "0140000003", Horaires = "10h-18h" },
                new PointDeVente { Nom = "Point de vente Lyon Part-Dieu", Adresse = "Centre Part-Dieu", Ville = "Lyon", Latitude = 45.7606, Longitude = 4.8590, Telephone = "0470000001", Horaires = "10h-19h" },
                new PointDeVente { Nom = "Point de vente Bordeaux Centre", Adresse = "Centre-ville", Ville = "Bordeaux", Latitude = 44.8412, Longitude = -0.5740, Telephone = "0556000001", Horaires = "10h-18h30" },
                new PointDeVente { Nom = "Point de vente Sfax Centre", Adresse = "Centre-ville", Ville = "Sfax", Latitude = 34.7406, Longitude = 10.7603, Telephone = "74000001", Horaires = "9h-18h" },
                new PointDeVente { Nom = "Point de vente Tunis Centre", Adresse = "Centre-ville", Ville = "Tunis", Latitude = 36.8065, Longitude = 10.1815, Telephone = "71000001", Horaires = "9h-18h" },
                new PointDeVente { Nom = "Point de vente Sousse Centre", Adresse = "Centre-ville", Ville = "Sousse", Latitude = 35.8256, Longitude = 10.6369, Telephone = "73000001", Horaires = "9h-18h" });

            await db.SaveChangesAsync();
        }
    }
}
