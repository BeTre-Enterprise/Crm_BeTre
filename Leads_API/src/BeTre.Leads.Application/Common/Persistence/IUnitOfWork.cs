namespace BeTre.Leads.Application.Common.Persistence;

public interface IUnitOfWork
{

    Task<int> CommitAsync(CancellationToken ct);

    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct);
}
