namespace BeTre.Leads.Application.Common.Contracts;

public sealed record PagedResult<T>(
    IReadOnlyCollection<T> items,
    int total,
    int page,
    int pageSize
);
