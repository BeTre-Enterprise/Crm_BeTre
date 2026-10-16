using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Domain.RateCard;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.RateCard.Repositories;

public sealed class RateCardRepository : IRateCardRepository
{
    private readonly LeadsDbContext _ctx;

    public RateCardRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(RateCardRate rate, CancellationToken ct)
    {
        if (rate is null) throw new ArgumentNullException(nameof(rate));
        return _ctx.RateCardRates.AddAsync(rate, ct).AsTask();
    }

    public void Remove(RateCardRate rate)
    {
        if (rate is null) throw new ArgumentNullException(nameof(rate));
        _ctx.RateCardRates.Remove(rate);
    }

    public async Task<PagedResult<RateCardRateDto>> SearchAsync(RateCardListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var rates = _ctx.RateCardRates.AsNoTracking().AsQueryable();

        if (request.laborRoleId is not null)
            rates = rates.Where(x => x.LaborRoleId == request.laborRoleId);

        if (!string.IsNullOrWhiteSpace(request.currency))
        {
            var currency = RateCardRate.NormalizeCurrency(request.currency);
            rates = rates.Where(x => x.Currency == currency);
        }

        if (request.referenceDate is not null)
            rates = rates.Where(x => x.ValidFrom <= request.referenceDate && (x.ValidTo == null || request.referenceDate <= x.ValidTo));

        var query = QueryDtos(rates, request.sortBy, request.sortDir);

        var total = await rates.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<RateCardRateDto>(items, total, page, pageSize);
    }

    public Task<RateCardRate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.RateCardRates.AsQueryable() : _ctx.RateCardRates.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<RateCardRateDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return QueryDtos(_ctx.RateCardRates.AsNoTracking().Where(x => x.Id == id))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<RateCardRateDto>> GetCurrentRatesAsync(Guid laborRoleId, string currency, DateTime referenceDate, CancellationToken ct)
    {
        var rates = _ctx.RateCardRates.AsNoTracking()
            .Where(x =>
                x.LaborRoleId == laborRoleId &&
                x.Currency == currency &&
                x.ValidFrom <= referenceDate &&
                (x.ValidTo == null || referenceDate <= x.ValidTo));

        return await QueryDtos(rates)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, (string Name, string? Level)>> GetLaborRoleDescriptorsAsync(
        IReadOnlyCollection<Guid> laborRoleIds,
        CancellationToken ct)
    {
        if (laborRoleIds is null || laborRoleIds.Count == 0)
            return new Dictionary<Guid, (string, string?)>();

        var wanted = laborRoleIds.Distinct().ToArray();

        var rows = await _ctx.LaborRoles
            .AsNoTracking()
            .Where(x => wanted.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.Level })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.Id, x => (x.Name, x.Level));
    }

    public Task<bool> LaborRoleExistsAsync(Guid laborRoleId, CancellationToken ct)
    {
        return _ctx.LaborRoles.AnyAsync(x => x.Id == laborRoleId && x.IsActive, ct);
    }

    public Task<bool> HasOverlapAsync(Guid laborRoleId, string currency, DateTime validFrom, DateTime? validTo, Guid? exceptId, CancellationToken ct)
    {
        var newEnd = validTo ?? DateTime.MaxValue;

        return _ctx.RateCardRates.AnyAsync(x =>
            x.LaborRoleId == laborRoleId &&
            x.Currency == currency &&
            (exceptId == null || x.Id != exceptId) &&
            x.ValidFrom <= newEnd &&
            validFrom <= (x.ValidTo ?? DateTime.MaxValue), ct);
    }

    private IQueryable<RateCardRateDto> QueryDtos(
        IQueryable<RateCardRate> rates,
        string? sortBy = null,
        string? sortDir = null)
    {
        var query =
            from rate in rates
            join role in _ctx.LaborRoles.AsNoTracking() on rate.LaborRoleId equals role.Id
            select new
            {
                Rate = rate,
                LaborRoleName = role.Name
            };

        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "laborroleid" => desc ? query.OrderByDescending(x => x.Rate.LaborRoleId) : query.OrderBy(x => x.Rate.LaborRoleId),
            "laborrolename" => desc ? query.OrderByDescending(x => x.LaborRoleName) : query.OrderBy(x => x.LaborRoleName),
            "hourlyrate" => desc ? query.OrderByDescending(x => x.Rate.HourlyRate) : query.OrderBy(x => x.Rate.HourlyRate),
            "currency" => desc ? query.OrderByDescending(x => x.Rate.Currency) : query.OrderBy(x => x.Rate.Currency),
            "validfrom" => desc ? query.OrderByDescending(x => x.Rate.ValidFrom) : query.OrderBy(x => x.Rate.ValidFrom),
            "validto" => desc ? query.OrderByDescending(x => x.Rate.ValidTo) : query.OrderBy(x => x.Rate.ValidTo),
            _ => desc ? query.OrderByDescending(x => x.Rate.CreatedAt) : query.OrderBy(x => x.Rate.CreatedAt)
        };

        return query.Select(x => new RateCardRateDto(
            x.Rate.Id,
            x.Rate.LaborRoleId,
            x.LaborRoleName,
            x.Rate.HourlyRate,
            x.Rate.Currency,
            x.Rate.ValidFrom,
            x.Rate.ValidTo,
            x.Rate.Notes,
            x.Rate.CreatedAt));
    }
}
