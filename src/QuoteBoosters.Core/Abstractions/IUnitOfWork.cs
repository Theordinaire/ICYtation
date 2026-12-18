namespace QuoteBoosters.Core.Abstractions;

/// <summary>Regroupe les modifications et les transactions, sans exposer EF Core au domaine.</summary>
public interface IUnitOfWork
{
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Transaction en cours. Libérée sans <see cref="CommitAsync"/>, elle est annulée.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}
