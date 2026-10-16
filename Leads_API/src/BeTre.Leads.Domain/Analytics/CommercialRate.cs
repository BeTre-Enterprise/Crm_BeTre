namespace BeTre.Leads.Domain.Analytics;

public readonly record struct CommercialRate(int Numerator, int Denominator)
{

    public decimal? Value =>
        Denominator <= 0
            ? null
            : decimal.Round((decimal)Numerator / Denominator, 4, MidpointRounding.AwayFromZero);

    public static CommercialRate None => new(0, 0);
}
