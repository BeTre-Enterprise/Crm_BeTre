using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Domain.Estimates;

namespace BeTre.Leads.Application.Modules.Estimates.Interfaces;

public interface IEstimateCalculationService
{
    Task<IReadOnlyCollection<EstimateLine>> BuildLinesWithRatesAsync(
        IReadOnlyCollection<EstimateLineRequest>? lines,
        string? currency,
        DateTime referenceDate,
        CancellationToken ct);
}
