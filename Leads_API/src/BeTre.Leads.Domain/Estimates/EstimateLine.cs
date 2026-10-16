using BeTre.Leads.Domain.Pricing;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Estimates;

public sealed class EstimateLine
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EstimateId { get; private set; }
    public Guid LaborRoleId { get; private set; }

    public string? LaborRoleName { get; private set; }

    public string? LaborRoleLevel { get; private set; }

    public string? Description { get; private set; }
    public decimal Hours { get; private set; }
    public decimal HourlyRateSnapshot { get; private set; }
    public decimal LineTotal { get; private set; }

    public int SortOrder { get; private set; }

    internal void MoveTo(int position) => SortOrder = position;

    private EstimateLine() { }

    public static EstimateLine Create(
        Guid laborRoleId,
        string? laborRoleName,
        string? laborRoleLevel,
        string? description,
        decimal hours,
        decimal hourlyRateSnapshot)
    {
        var line = new EstimateLine { Id = Guid.NewGuid() };
        line.ApplyData(laborRoleId, laborRoleName, laborRoleLevel, description, hours, hourlyRateSnapshot);
        return line;
    }

    private void ApplyData(
        Guid laborRoleId,
        string? laborRoleName,
        string? laborRoleLevel,
        string? description,
        decimal hours,
        decimal hourlyRateSnapshot)
    {
        if (laborRoleId == Guid.Empty)
            throw new DomainException("LaborRoleId e obrigatorio.");

        if (hours <= 0)
            throw new DomainException("Hours deve ser maior que zero.");

        if (hourlyRateSnapshot <= 0)
            throw new DomainException("HourlyRateSnapshot deve ser maior que zero.");

        LaborRoleId = laborRoleId;
        LaborRoleName = TrimToNull(laborRoleName);
        LaborRoleLevel = TrimToNull(laborRoleLevel);
        Description = TrimToNull(description);
        Hours = hours;
        HourlyRateSnapshot = hourlyRateSnapshot;

        LineTotal = PricingCalculator.Money(hours * hourlyRateSnapshot);
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
