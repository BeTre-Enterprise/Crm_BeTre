using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Application.Modules.Proposals.Dtos;

public sealed record ProposalListRequest(
    int page = 1,
    int pageSize = 20,
    Guid? opportunityId = null,
    ProposalStatus? status = null,
    string? sortBy = null,
    string? sortDir = null,

    bool includeRemoved = false);

public sealed record ProposalCancelRequest(string reason);

public sealed record ProposalHardDeleteRefusalDto(
    Guid ProposalId,
    IReadOnlyList<string> Blockers,
    string Alternative);

public sealed record ProposalItemRequest(
    Guid? serviceCatalogItemId,
    string title,
    string? description,
    decimal quantity,
    decimal unitPrice,
    string? nature = null,
    string? recurrenceFrequency = null,
    int? recurrenceInterval = null,
    DateTime? recurrenceStartAt = null,
    DateTime? recurrenceEndAt = null,
    int? recurrenceCycleCount = null,
    string? consideration = null);

public sealed record ProposalSectionRequest(
    string title,
    string content,
    int sortOrder,
    bool isActive = true,
    string type = "Text");

public sealed record ProposalUpsertRequest(
    DateTime? validUntil,
    string? notes,
    IReadOnlyCollection<ProposalItemRequest>? items,
    string? currency = null,
    decimal? markupPercent = null,
    decimal? discountAmount = null,
    string? discountDescription = null,
    decimal? adjustmentAmount = null,
    string? adjustmentDescription = null,
    bool showItemUnitPrices = true,
    bool showItemTotals = true,
    bool showMarkup = false,
    bool showInternalCosts = false,
    byte[]? rowVersion = null,
    IReadOnlyCollection<ProposalSectionRequest>? sections = null);

public sealed record ProposalFromEstimateRequest(Guid estimateId);

public sealed record ProposalRejectRequest(
    string reason,
    bool markOpportunityAsLost = false,
    Guid? lossReasonId = null);
public sealed record ProposalSendRequest(bool sendEmail = false, IReadOnlyCollection<string>? recipients = null);

public sealed record ProposalRevisionRequest(string reason);

public sealed record ProposalVersionSummaryDto(
    Guid Id,
    int Version,
    string Status,
    decimal FinalPrice,
    string Currency,
    DateTime? ValidUntil,
    DateTime? SentAt,
    DateTime? AcceptedAt,
    DateTime? RejectedAt,
    string? RejectedReason,
    DateTime? CancelledAt,
    string? CancelReason,
    Guid? DerivedFromProposalId,
    string? RevisionReason,
    DateTime CreatedAt)
{

    public string EffectiveStatus =>
        Enum.TryParse<ProposalStatus>(Status, out var parsed)
            ? ProposalExpiry.Resolve(parsed, ValidUntil, DateTime.UtcNow).ToString()
            : Status;
}

public sealed record ProposalPdfDocumentDto(
    byte[] Content,
    string FileName,
    string ContentType,
    Guid? ProposalAttachmentId,
    Guid? OpportunityAttachmentId);

public sealed record ProposalItemDto(
    Guid Id,
    Guid? ServiceCatalogItemId,
    string? ServiceCatalogItemName,
    string Title,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Total,
    string Nature,
    string? ServiceCatalogCode,
    string? RecurrenceFrequency,
    int? RecurrenceInterval,
    DateTime? RecurrenceStartAt,
    DateTime? RecurrenceEndAt,
    int? RecurrenceCycleCount,
    bool IsIndefinite,
    string? Consideration);

public sealed record ProposalSectionDto(
    Guid Id,
    string Title,
    string Content,
    int SortOrder,
    bool IsActive,
    string Type);

public sealed record ProposalDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    ProposalStatus Status,
    DateTime? ValidUntil,
    DateTime? SentAt,
    DateTime? AcceptedAt,
    DateTime? RejectedAt,
    string? RejectedReason,
    string? Notes,
    decimal TotalCost,
    string Currency,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    string? DiscountDescription,
    decimal AdjustmentAmount,
    string? AdjustmentDescription,
    bool ShowItemUnitPrices,
    bool ShowItemTotals,
    bool ShowMarkup,
    bool ShowInternalCosts,
    DateTime? ReturnedToDraftAt,
    string? ReturnToDraftReason,
    DateTime? CancelledAt,
    string? CancelReason,
    bool IsDeleted,
    DateTime? DeletedAt,
    string? DeleteReason,
    decimal FinalPrice,
    decimal Total,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion)
{

    public ProposalStatus EffectiveStatus =>
        ProposalExpiry.Resolve(Status, ValidUntil, DateTime.UtcNow);

    public bool IsExpired => EffectiveStatus == ProposalStatus.Expired;
}

public sealed record ProposalDetailsDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    ProposalStatus Status,
    DateTime? ValidUntil,
    DateTime? SentAt,
    DateTime? AcceptedAt,
    DateTime? RejectedAt,
    string? RejectedReason,
    string? Notes,
    decimal TotalCost,
    string Currency,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    string? DiscountDescription,
    decimal AdjustmentAmount,
    string? AdjustmentDescription,
    bool ShowItemUnitPrices,
    bool ShowItemTotals,
    bool ShowMarkup,
    bool ShowInternalCosts,
    DateTime? ReturnedToDraftAt,
    string? ReturnToDraftReason,
    DateTime? CancelledAt,
    string? CancelReason,
    bool IsDeleted,
    DateTime? DeletedAt,
    string? DeleteReason,
    decimal FinalPrice,
    decimal Total,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion,
    IReadOnlyCollection<ProposalItemDto> Items,
    IReadOnlyCollection<ProposalSectionDto> Sections)
{

    public ProposalStatus EffectiveStatus =>
        ProposalExpiry.Resolve(Status, ValidUntil, DateTime.UtcNow);

    public bool IsExpired => EffectiveStatus == ProposalStatus.Expired;
}
