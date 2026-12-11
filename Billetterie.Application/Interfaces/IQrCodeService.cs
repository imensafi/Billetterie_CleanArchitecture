namespace Billetterie.Application.Interfaces
{
    // Génération du QR code (implémenté dans la couche Infrastructure)
    public interface IQrCodeService
    {
        byte[] GenererPng(string contenu);
    }
}
