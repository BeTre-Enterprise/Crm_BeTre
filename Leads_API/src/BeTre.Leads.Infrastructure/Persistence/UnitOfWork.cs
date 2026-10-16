using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Common.Errors;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly LeadsDbContext _ctx;

    public UnitOfWork(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<int> CommitAsync(CancellationToken ct)
    {
        try
        {
            return await _ctx.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictException("Registro alterado por outro processo.", "concurrency_conflict", ex);
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        if (!_ctx.Database.IsRelational() || _ctx.Database.CurrentTransaction is not null)
            return await operation(ct);

        await using var transaction = await _ctx.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
