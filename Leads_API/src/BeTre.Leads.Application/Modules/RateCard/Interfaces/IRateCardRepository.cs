using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Domain.RateCard;

namespace BeTre.Leads.Application.Modules.RateCard.Interfaces;

public interface IRateCardRepository
{
    Task AddAsync(RateCardRate rate, CancellationToken ct);
    void Remove(RateCardRate rate);
    Task<PagedResult<RateCardRateDto>> SearchAsync(RateCardListRequest request, CancellationToken ct);
    Task<RateCardRate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<RateCardRateDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<RateCardRateDto>> GetCurrentRatesAsync(Guid laborRoleId, string currency, DateTime referenceDate, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, (string Name, string? Level)>> GetLaborRoleDescriptorsAsync(
        IReadOnlyCollection<Guid> laborRoleIds,
        CancellationToken ct);
    Task<bool> LaborRoleExistsAsync(Guid laborRoleId, CancellationToken ct);
    Task<bool> HasOverlapAsync(Guid laborRoleId, string currency, DateTime validFrom, DateTime? validTo, Guid? exceptId, CancellationToken ct);
}
