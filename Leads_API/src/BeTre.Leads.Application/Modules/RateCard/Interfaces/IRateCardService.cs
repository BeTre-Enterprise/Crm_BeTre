using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.RateCard.Dtos;

namespace BeTre.Leads.Application.Modules.RateCard.Interfaces;

public interface IRateCardService
{
    Task<PagedResult<RateCardRateDto>> SearchAsync(RateCardListRequest request, CancellationToken ct);
    Task<RateCardRateDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<RateCardRateDto?> GetCurrentAsync(Guid laborRoleId, DateTime? referenceDate, string? currency, CancellationToken ct);
    Task<RateCardRateDto> CreateAsync(RateCardUpsertRequest request, CancellationToken ct);
    Task<RateCardRateDto?> UpdateAsync(Guid id, RateCardUpsertRequest request, CancellationToken ct);
    Task<RateCardRateDto?> CloseAsync(Guid id, RateCardCloseRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
