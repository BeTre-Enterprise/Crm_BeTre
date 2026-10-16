using BeTre.Leads.Application.Modules.Crm.Dtos;
using BeTre.Leads.Application.Modules.Crm.Interfaces;

namespace BeTre.Leads.Application.Modules.Crm;

public sealed class CrmDashboardService : ICrmDashboardService
{
    private readonly ICrmDashboardRepository _repository;

    public CrmDashboardService(ICrmDashboardRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<CrmOverviewDto> GetOverviewAsync(CrmDashboardQueryRequest request, CancellationToken ct)
    {
        return _repository.GetOverviewAsync(Normalize(request), ct);
    }

    public Task<CrmMyWorkDto> GetMyWorkAsync(Guid ownerId, CrmDashboardQueryRequest request, CancellationToken ct)
    {
        if (ownerId == Guid.Empty)
            throw new ArgumentException("OwnerId invalido.", nameof(ownerId));

        return _repository.GetMyWorkAsync(ownerId, Normalize(request with { ownerId = ownerId }), ct);
    }

    private static CrmDashboardQueryRequest Normalize(CrmDashboardQueryRequest request)
    {
        var from = NormalizeUtc(request.from);
        var to = NormalizeUtc(request.to);

        if (from is not null && to is not null && from > to)
            throw new ArgumentException("from deve ser menor ou igual a to.");

        return request with
        {
            from = from,
            to = to
        };
    }

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (value is null)
            return null;

        return value.Value.Kind == DateTimeKind.Utc
            ? value.Value
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }
}
