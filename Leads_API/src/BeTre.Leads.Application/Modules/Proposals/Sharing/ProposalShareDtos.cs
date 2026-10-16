namespace BeTre.Leads.Application.Modules.Proposals.Sharing;

public sealed record ProposalShareLinkCreatedDto(
    string Token,
    string Url,
    DateTime ExpiresAt,
    DateTime CreatedAt);

public sealed record ProposalShareLinkStatusDto(
    Guid ProposalId,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsOpen,
    DateTime? RevokedAt,
    string? RevokedReason,
    int ViewCount,
    DateTime? LastViewedAt,
    string? Decision,
    DateTime? DecidedAt,
    string? DecidedByName,
    string? DecidedByEmail,
    string? DecisionComment);

public sealed record ProposalShareLinkCreateRequest(int? expiresInDays = null);
public sealed record ProposalShareLinkRevokeRequest(string? reason = null);

public sealed record PublicProposalItemDto(
    string Title,
    string? Description,
    string Nature,
    decimal Quantity,
    decimal UnitPrice,
    decimal Total,
    string? RecurrenceFrequency,
    int? RecurrenceInterval,
    int? RecurrenceCycleCount,
    bool IsIndefinite,
    string? Consideration);

public sealed record PublicProposalSectionDto(string Title, string Content);

public sealed record PublicProposalDto(
    string CompanyName,
    int Version,
    string Status,
    DateTime? ValidUntil,
    bool IsExpired,
    bool CanDecide,
    string Currency,
    decimal FinalPrice,
    bool ShowItemUnitPrices,
    bool ShowItemTotals,
    string? Notes,
    IReadOnlyCollection<PublicProposalItemDto> Items,
    IReadOnlyCollection<PublicProposalSectionDto> Sections);

public sealed record PublicProposalDecisionRequest(
    string name,
    string email,
    string? comment = null);

public sealed record PublicProposalDecisionResultDto(
    string Decision,
    DateTime DecidedAt,
    string Message);
