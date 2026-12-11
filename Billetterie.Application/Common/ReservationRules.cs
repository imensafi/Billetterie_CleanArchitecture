using System.Security.Cryptography;

namespace Billetterie.Application.Common
{
    // Règles des réservations en point de vente
    public static class ReservationRules
    {
        public const int DelaiPaiementHeures = 48;        // temps laissé pour payer au point de vente
        public const int MargeAvantEvenementHeures = 2;   // la réservation expire au plus tard 2 h avant le début
        public const int DelaiMinimumHeures = 1;          // il faut au moins 1 h pour aller payer
    }

    public static class CodeBilletGenerator
    {
        public const string PrefixeQr = "BILLETTERIE:";

        // Code aléatoire non devinable (64 bits), ex. TKT-9F2A61C07B3D54E8
        public static string Generer() => "TKT-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

        public static string GenererReference(string prefixe) => prefixe + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5));

        // Accepte le contenu complet du QR code ("BILLETTERIE:TKT-...") ou le code seul
        public static string Normaliser(string contenuScanne)
        {
            var s = (contenuScanne ?? string.Empty).Trim();
            return s.StartsWith(PrefixeQr, StringComparison.OrdinalIgnoreCase) ? s[PrefixeQr.Length..].Trim() : s;
        }
    }

    public static class Geo
    {
        // Distance à vol d'oiseau entre deux points GPS (formule de Haversine), en km
        public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double rayonTerreKm = 6371.0;
            static double Rad(double d) => d * Math.PI / 180.0;

            var dLat = Rad(lat2 - lat1);
            var dLon = Rad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return rayonTerreKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}
