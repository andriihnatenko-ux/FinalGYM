namespace Application.Common.Interfaces;

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);

    Task RollbackAsync(CancellationToken cancellationToken);
}

public interface ITransactionManager
{
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
