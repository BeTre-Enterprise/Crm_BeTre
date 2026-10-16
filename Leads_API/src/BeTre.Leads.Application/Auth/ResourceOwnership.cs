namespace BeTre.Leads.Application.Auth;

public readonly record struct ResourceOwnership(Guid? OwnerUserId, Guid? CreatedByUserId)
{

    public bool BelongsTo(Guid userId)
    {
        if (userId == Guid.Empty)
            return false;

        if (OwnerUserId is { } owner)
            return owner == userId;

        return CreatedByUserId is { } creator && creator == userId;
    }
}

public static class ResourceAccess
{

    public static bool Allows(OwnershipScope scope, ResourceOwnership ownership, Guid userId) => scope switch
    {
        OwnershipScope.All => true,
        OwnershipScope.Mine => ownership.BelongsTo(userId),
        _ => false,
    };
}

public interface IResourceOwnershipReader
{

    Task<ResourceOwnership?> GetOpportunityOwnershipAsync(Guid id, CancellationToken ct);

    Task<ResourceOwnership?> GetActivityOwnershipAsync(Guid id, CancellationToken ct);

    Task<ResourceOwnership?> GetEstimateOwnershipAsync(Guid id, CancellationToken ct);
}
