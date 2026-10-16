using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Companies.Dtos;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Companies.Repositories;

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly LeadsDbContext _ctx;

    public CompanyRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Company company, CancellationToken ct)
    {
        if (company is null) throw new ArgumentNullException(nameof(company));
        return _ctx.Companies.AddAsync(company, ct).AsTask();
    }

    public async Task<PagedResult<CompanyDto>> SearchAsync(CompanyListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.Companies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x =>
                x.Name.Contains(term) ||
                (x.TradeName != null && x.TradeName.Contains(term)) ||
                (x.Cnpj != null && x.Cnpj.Contains(term)));
        }

        if (request.ownerId is not null)
            query = query.Where(x => x.OwnerUserId == request.ownerId);

        if (request.isArchived is not null)
            query = query.Where(x => x.IsArchived == request.isArchived);

        query = ApplySort(query, request.sortBy, request.sortDir);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CompanyDto(
                x.Id,
                x.Name,
                x.TradeName,
                x.Cnpj,
                x.Website,
                x.Industry,
                x.SizeRange,
                x.Notes,
                x.OwnerUserId,
                x.CreatedAt,
                x.UpdatedAt,
                x.IsArchived,
                x.RowVersion))
            .ToListAsync(ct);

        return new PagedResult<CompanyDto>(items, total, page, pageSize);
    }

    public Task<Company?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Companies.AsQueryable() : _ctx.Companies.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }

    public Task<bool> CnpjExistsAsync(string cnpj, Guid? exceptId, CancellationToken ct)
    {
        return _ctx.Companies.AnyAsync(x => x.Cnpj == cnpj && (exceptId == null || x.Id != exceptId), ct);
    }

    private static IQueryable<Company> ApplySort(IQueryable<Company> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "tradename" => desc ? query.OrderByDescending(x => x.TradeName) : query.OrderBy(x => x.TradeName),
            "cnpj" => desc ? query.OrderByDescending(x => x.Cnpj) : query.OrderBy(x => x.Cnpj),
            "industry" => desc ? query.OrderByDescending(x => x.Industry) : query.OrderBy(x => x.Industry),
            "sizerange" => desc ? query.OrderByDescending(x => x.SizeRange) : query.OrderBy(x => x.SizeRange),
            "owneruserid" => desc ? query.OrderByDescending(x => x.OwnerUserId) : query.OrderBy(x => x.OwnerUserId),
            "isarchived" => desc ? query.OrderByDescending(x => x.IsArchived) : query.OrderBy(x => x.IsArchived),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
