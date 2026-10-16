namespace BeTre.Leads.Domain.Opportunities.Terms;

public sealed record OpportunityCommercialSummary(
    string? Currency,
    bool HasMixedCurrency,
    decimal OneTimeTotal,
    decimal Mrr,
    decimal Arr,
    decimal? Tcv,
    bool IsTcvIndeterminate,
    decimal? WeightedOneTime,
    decimal? WeightedMrr,
    decimal? WeightedTcv,
    int NonFinancialTermCount);
