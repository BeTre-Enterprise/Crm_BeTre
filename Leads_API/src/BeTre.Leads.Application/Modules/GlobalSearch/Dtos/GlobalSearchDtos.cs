namespace BeTre.Leads.Application.Modules.GlobalSearch.Dtos;

public enum GlobalSearchEntityType
{
    Lead = 1,
    Company = 2,
    Contact = 3,
    Opportunity = 4,
    Estimate = 5,
    Proposal = 6,
    User = 7,
    ServiceCatalogItem = 8,
    LaborRole = 9,
    OpportunityStage = 10,
    OpportunityCategory = 11,
    PricingTemplate = 12,
    RateCard = 13
}

public sealed record GlobalSearchMatchDto(string Field, string Value);

public sealed record GlobalSearchHitDto(
    Guid Id,
    GlobalSearchEntityType EntityType,
    string Title,
    string? Subtitle,

    string ActionUrl,
    IReadOnlyCollection<GlobalSearchMatchDto> Matches,
    int Score);

public sealed record GlobalSearchResponseDto(
    IReadOnlyCollection<GlobalSearchHitDto> Items,

    IReadOnlyCollection<GlobalSearchEntityType> SkippedForPermission);
