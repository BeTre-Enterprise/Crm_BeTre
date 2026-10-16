using BeTre.Leads.Application.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Auth;

public sealed class ResourceOwnershipReader : IResourceOwnershipReader
{
    private readonly LeadsDbContext _db;

    public ResourceOwnershipReader(LeadsDbContext db) => _db = db;

    public async Task<ResourceOwnership?> GetOpportunityOwnershipAsync(Guid id, CancellationToken ct)
    {
        var owner = await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.Id == id)
            .Select(opportunity => new { opportunity.OwnerUserId })
            .FirstOrDefaultAsync(ct);

        return owner is null ? null : new ResourceOwnership(owner.OwnerUserId, null);
    }

    public async Task<ResourceOwnership?> GetActivityOwnershipAsync(Guid id, CancellationToken ct)
    {
        var owner = await _db.Activities
            .AsNoTracking()
            .Where(activity => activity.Id == id)
            .Select(activity => new { activity.OwnerUserId })
            .FirstOrDefaultAsync(ct);

        return owner is null ? null : new ResourceOwnership(owner.OwnerUserId, null);
    }

    public async Task<ResourceOwnership?> GetEstimateOwnershipAsync(Guid id, CancellationToken ct)
    {

        var owner = await _db.Estimates
            .AsNoTracking()
            .Where(estimate => estimate.Id == id)
            .Join(
                _db.Opportunities.AsNoTracking(),
                estimate => estimate.OpportunityId,
                opportunity => opportunity.Id,
                (_, opportunity) => new { opportunity.OwnerUserId })
            .FirstOrDefaultAsync(ct);

        return owner is null ? null : new ResourceOwnership(owner.OwnerUserId, null);
    }
}
