namespace BeTre.Leads.Domain.Opportunities.Terms;

public static class OpportunityCommercialMetrics
{

    public static OpportunityCommercialSummary Summarize(
        IEnumerable<OpportunityTerm> terms,
        decimal? probability)
    {
        ArgumentNullException.ThrowIfNull(terms);

        var all = terms as IReadOnlyCollection<OpportunityTerm> ?? terms.ToList();

        var financial = all
            .Where(x => x.Nature != OpportunityTermNature.NonFinancial && x.Amount is not null)
            .ToList();

        var nonFinancialCount = all.Count(x => x.Nature == OpportunityTermNature.NonFinancial);

        var currencies = financial
            .Select(x => x.Currency ?? OpportunityTerm.DefaultCurrency)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (currencies.Count > 1)
        {
            return new OpportunityCommercialSummary(
                Currency: null,
                HasMixedCurrency: true,
                OneTimeTotal: 0m,
                Mrr: 0m,
                Arr: 0m,
                Tcv: null,
                IsTcvIndeterminate: true,
                WeightedOneTime: null,
                WeightedMrr: null,
                WeightedTcv: null,
                NonFinancialTermCount: nonFinancialCount);
        }

        var currency = currencies.Count == 1 ? currencies[0] : null;

        var oneTimeTotal = Round(financial
            .Where(x => x.Nature == OpportunityTermNature.OneTime)
            .Sum(x => x.Amount ?? 0m));

        var recurring = financial.Where(x => x.Nature == OpportunityTermNature.Recurring).ToList();

        var mrr = Round(recurring.Sum(term =>
        {
            var period = term.PeriodInMonths();
            return period is > 0 ? (term.Amount ?? 0m) / period.Value : 0m;
        }));

        var arr = Round(mrr * 12m);

        var recurringTotal = 0m;
        var indeterminate = false;

        foreach (var term in recurring)
        {
            var charges = ChargeCount(term);
            if (charges is null)
            {
                indeterminate = true;
                continue;
            }

            recurringTotal += (term.Amount ?? 0m) * charges.Value;
        }

        decimal? tcv = indeterminate ? null : Round(oneTimeTotal + recurringTotal);

        var weight = probability is >= 0 and <= 1 ? probability : null;

        return new OpportunityCommercialSummary(
            Currency: currency,
            HasMixedCurrency: false,
            OneTimeTotal: oneTimeTotal,
            Mrr: mrr,
            Arr: arr,
            Tcv: tcv,
            IsTcvIndeterminate: indeterminate,
            WeightedOneTime: weight is null ? null : Round(oneTimeTotal * weight.Value),
            WeightedMrr: weight is null ? null : Round(mrr * weight.Value),
            WeightedTcv: weight is null || tcv is null ? null : Round(tcv.Value * weight.Value),
            NonFinancialTermCount: nonFinancialCount);
    }

    private static int? ChargeCount(OpportunityTerm term)
    {
        if (term.IsIndefinite)
            return null;

        if (term.CycleCount is { } cycles)
            return cycles;

        if (term.StartDate is not { } start || term.EndDate is not { } end)
            return null;

        var period = term.PeriodInMonths();
        if (period is not > 0)
            return null;

        var months = ((end.Year - start.Year) * 12) + (end.Month - start.Month);
        if (end.Day < start.Day)
            months -= 1;

        if (months < 0)
            return null;

        return (months / period.Value) + 1;
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
