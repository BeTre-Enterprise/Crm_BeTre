using BeTre.Leads.Domain.Opportunities.Terms;

namespace BeTre.Leads.Application.Modules.Opportunities.Terms;

public sealed record OpportunityCommercialSummaryDto(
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
    int NonFinancialTermCount)
{
    public static OpportunityCommercialSummaryDto From(OpportunityCommercialSummary summary) => new(
        summary.Currency,
        summary.HasMixedCurrency,
        summary.OneTimeTotal,
        summary.Mrr,
        summary.Arr,
        summary.Tcv,
        summary.IsTcvIndeterminate,
        summary.WeightedOneTime,
        summary.WeightedMrr,
        summary.WeightedTcv,
        summary.NonFinancialTermCount);
}
