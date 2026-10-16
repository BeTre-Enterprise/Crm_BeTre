namespace BeTre.Leads.Application.Common.Contracts;

public static class Pagination
{

    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var normalizedPage = page <= 0 ? 1 : page;
        var normalizedPageSize = pageSize is <= 0 or > MaxPageSize ? DefaultPageSize : pageSize;

        return (normalizedPage, normalizedPageSize);
    }

    public static int Skip(int page, int pageSize)
    {
        var (normalizedPage, normalizedPageSize) = Normalize(page, pageSize);
        return (normalizedPage - 1) * normalizedPageSize;
    }
}
