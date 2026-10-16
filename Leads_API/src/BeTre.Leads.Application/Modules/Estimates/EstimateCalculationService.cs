using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.RateCard;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Estimates;

public sealed class EstimateCalculationService : IEstimateCalculationService
{
    private readonly IRateCardRepository _rateCardRepository;

    public EstimateCalculationService(IRateCardRepository rateCardRepository)
    {
        _rateCardRepository = rateCardRepository;
    }

    public async Task<IReadOnlyCollection<EstimateLine>> BuildLinesWithRatesAsync(
        IReadOnlyCollection<EstimateLineRequest>? lines,
        string? currency,
        DateTime referenceDate,
        CancellationToken ct)
    {
        if (lines is null || lines.Count == 0)
            return Array.Empty<EstimateLine>();

        var result = new List<EstimateLine>(lines.Count);
        var normalizedCurrency = RateCardRate.NormalizeCurrency(currency);

        var descriptors = await _rateCardRepository.GetLaborRoleDescriptorsAsync(
            lines.Select(x => x.laborRoleId).ToArray(), ct);

        foreach (var line in lines)
        {
            var rates = await _rateCardRepository.GetCurrentRatesAsync(line.laborRoleId, normalizedCurrency, referenceDate, ct);
            if (rates.Count == 0)
                throw new ValidationException("Este papel não possui preço vigente para a moeda e a data da estimativa. Cadastre um período válido na Tabela de preços.");

            if (rates.Count > 1)
                throw new ValidationException("Há mais de um preço vigente para este papel na data da estimativa. Revise os períodos na Tabela de preços.");

            descriptors.TryGetValue(line.laborRoleId, out var descriptor);

            result.Add(EstimateLine.Create(
                line.laborRoleId,
                descriptor.Name,
                descriptor.Level,
                line.description,
                line.hours,
                rates[0].HourlyRate));
        }

        return result;
    }
}
