using Billetterie.Application.Interfaces;
using QRCoder;

namespace Billetterie.Infrastructure.Services
{
    // Génère le QR code en PNG (bibliothèque QRCoder, sans dépendance graphique)
    public class QrCodeService : IQrCodeService
    {
        public byte[] GenererPng(string contenu)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(data);
            return png.GetGraphic(10);
        }
    }
}
