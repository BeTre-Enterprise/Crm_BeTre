namespace BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;

public sealed record CommercialAgreementItemDto(
    Guid Id,
    Guid ProposalItemId,
    int SortOrder,
    string Title,
    string? Description,
    string Nature,
    decimal Quantity,
    decimal UnitPrice,
    decimal Total,
    string? RecurrenceFrequency,
    int? RecurrenceInterval,
    DateTime? RecurrenceStartAt,
    DateTime? RecurrenceEndAt,
    int? RecurrenceCycleCount,
    bool IsIndefinite,
    string? Consideration,
    string? ServiceCatalogCode,
    string? ServiceCatalogName);

public sealed record CommercialAgreementPartyDto(
    Guid ContactId,
    string ContactName,
    string Role,
    bool IsPrimary);

public sealed record CommercialAgreementDto(
    Guid Id,
    Guid ProposalId,
    Guid ProposalIdentityId,
    int VersionNumber,
    Guid OpportunityId,
    Guid CompanyId,
    string CompanyName,
    Guid? OwnerUserId,
    string? OwnerName,
    string Currency,
    decimal TotalCost,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    string? DiscountDescription,
    decimal AdjustmentAmount,
    string? AdjustmentDescription,
    decimal FinalPrice,
    decimal OneTimeTotal,
    decimal RecurringTotalPerCycle,
    DateTime? ValidUntil,
    string? Notes,
    DateTime AcceptedAt,
    string AcceptanceMethod,
    string? AcceptanceContext,
    Guid? LegalDocumentAttachmentId,
    DateTime? LegalDocumentAttachedAt,
    DateTime CreatedAt,
    IReadOnlyCollection<CommercialAgreementItemDto> Items,
    IReadOnlyCollection<CommercialAgreementPartyDto> Parties);

public sealed record CommercialAgreementLegalDocumentRequest(Guid attachmentId);
