namespace Billetterie.Application.Interfaces
{
    // Unit of Work : les repositories préparent les changements, UNE seule sauvegarde les valide ensemble.
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
