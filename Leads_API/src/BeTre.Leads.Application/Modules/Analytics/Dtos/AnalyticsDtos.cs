namespace BeTre.Leads.Application.Modules.Analytics.Dtos;

public sealed record AnalyticsQueryRequest(
    DateTime? From = null,
    DateTime? To = null,
    Guid? OwnerId = null,
    Guid? SourceId = null,
    Guid? CategoryId = null,
    string? TimeZoneId = null);

public sealed record RateDto(decimal? Value, int Numerator, int Denominator);

public sealed record DurationDto(decimal? AverageDays, decimal? MedianDays, int SampleSize);

public sealed record StageThroughputDto(
    Guid StageId,
    string StageName,
    int SortOrder,
    int OpenCount,
    decimal OpenValue,
    int EnteredInPeriod,
    int AdvancedInPeriod,
    RateDto AdvanceRate,
    DurationDto TimeInStage);

public sealed record DimensionSliceDto(
    Guid? Id,
    string Label,
    int Count,
    decimal Value);

public sealed record PipelineAnalyticsDto(
    DateTime GeneratedAtUtc,
    DateTime? From,
    DateTime? To,
    string TimeZoneId,
    int OpenCount,
    decimal OpenValue,
    decimal? WeightedPipeline,
    decimal? AverageTicket,
    decimal Mrr,
    decimal Arr,
    decimal? Tcv,

    int TcvIndeterminateCount,
    IReadOnlyCollection<StageThroughputDto> Stages,
    IReadOnlyCollection<DimensionSliceDto> BySource,
    IReadOnlyCollection<DimensionSliceDto> ByOwner,
    IReadOnlyCollection<DimensionSliceDto> ByCategory);

public sealed record ConversionAnalyticsDto(
    DateTime GeneratedAtUtc,
    DateTime? From,
    DateTime? To,
    string TimeZoneId,
    int WonCount,
    int LostCount,
    decimal WonValue,
    RateDto WinRate,
    RateDto LossRate,

    RateDto LeadConversion,
    DurationDto SalesCycle,
    IReadOnlyCollection<DimensionSliceDto> LossReasons,
    IReadOnlyCollection<DimensionSliceDto> DisqualificationReasons,

    int StalledCount,
    int ProposalsPending,
    int ProposalsExpired);
