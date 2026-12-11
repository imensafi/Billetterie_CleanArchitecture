namespace Billetterie.Application.Interfaces
{
    // Utilisateur du token JWT de la requête courante (implémenté dans la couche Api)
    public interface ICurrentUserService
    {
        string? UserId { get; }
        bool IsAdmin { get; }
    }
}
