using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Domain.RateCard;
using FluentValidation;

using BeTre.Leads.Domain.Shared.Exceptions;
namespace BeTre.Leads.Application.Modules.RateCard;

public sealed class RateCardService : IRateCardService
{
    private readonly IRateCardRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<RateCardUpsertRequest> _validator;

    public RateCardService(
        IRateCardRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<RateCardUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<PagedResult<RateCardRateDto>> SearchAsync(RateCardListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<RateCardRateDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<RateCardRateDto?> GetCurrentAsync(Guid laborRoleId, DateTime? referenceDate, string? currency, CancellationToken ct)
    {
        if (laborRoleId == Guid.Empty)
            throw new ValidationException("LaborRoleId invalido.");

        var normalizedCurrency = RateCardRate.NormalizeCurrency(currency);
        var effectiveDate = referenceDate is null or { Year: 1 } ? DateTime.UtcNow : referenceDate.Value;
        var currentRates = await _repo.GetCurrentRatesAsync(laborRoleId, normalizedCurrency, effectiveDate, ct);

        if (currentRates.Count > 1)
            throw new ValidationException("Mais de uma taxa vigente encontrada para o perfil/moeda/data.");

        return currentRates.SingleOrDefault();
    }

    public async Task<RateCardRateDto> CreateAsync(RateCardUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: null, ct);

        var rate = RateCardRate.Create(
            request.laborRoleId,
            request.hourlyRate,
            request.currency,
            request.validFrom,
            request.validTo,
            request.notes);

        await _repo.AddAsync(rate, ct);
        await CommitRespectingOverlapAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(rate.Id, ct) ?? Map(rate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.RateCardCreate,
            EntityType: "RateCardRate",
            EntityId: rate.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<RateCardRateDto?> UpdateAsync(Guid id, RateCardUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: id, ct);

        var rate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (rate is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(rate));
        rate.Update(
            request.laborRoleId,
            request.hourlyRate,
            request.currency,
            request.validFrom,
            request.validTo,
            request.notes,
            DateTime.UtcNow);

        await CommitRespectingOverlapAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(rate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.RateCardUpdate,
            EntityType: "RateCardRate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<RateCardRateDto?> CloseAsync(Guid id, RateCardCloseRequest request, CancellationToken ct)
    {
        var rate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (rate is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(rate));
        rate.CloseValidity(request.validTo, request.notes, DateTime.UtcNow);

        var normalizedCurrency = RateCardRate.NormalizeCurrency(rate.Currency);
        if (await _repo.HasOverlapAsync(rate.LaborRoleId, normalizedCurrency, rate.ValidFrom, rate.ValidTo, id, ct))
            throw new ValidationException("Vigencia sobreposta para o mesmo perfil e moeda.");

        await CommitRespectingOverlapAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(rate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.RateCardClose,
            EntityType: "RateCardRate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var rate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (rate is null)
            return false;

        if (rate.ValidFrom <= DateTime.UtcNow)
        {
            throw new DomainException(
                "Faixa de preco que ja entrou em vigor nao pode ser excluida: ela explica o valor "
                + "de estimativas ja montadas. Encerre a vigencia em POST /api/v1/rate-card/{id}/close.");
        }

        var oldValues = JsonSerializer.Serialize(Map(rate));
        _repo.Remove(rate);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.RateCardDelete,
            EntityType: "RateCardRate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);

        return true;
    }

    private async Task CommitRespectingOverlapAsync(CancellationToken ct)
    {
        try
        {
            await _uow.CommitAsync(ct);
        }
        catch (Exception ex) when (IsRateCardUniqueViolation(ex))
        {
            throw new ValidationException("Vigencia sobreposta para o mesmo perfil e moeda.");
        }
    }

    private static bool IsRateCardUniqueViolation(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains("UX_RateCardRates_", StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private async Task ValidateAsync(RateCardUpsertRequest request, Guid? exceptId, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        if (!await _repo.LaborRoleExistsAsync(request.laborRoleId, ct))
            throw new ValidationException("LaborRoleId nao encontrado.");

        var normalizedCurrency = RateCardRate.NormalizeCurrency(request.currency);
        if (await _repo.HasOverlapAsync(request.laborRoleId, normalizedCurrency, request.validFrom, request.validTo, exceptId, ct))
            throw new ValidationException("Vigencia sobreposta para o mesmo perfil e moeda.");
    }

    private static RateCardRateDto Map(RateCardRate rate)
    {
        return new RateCardRateDto(
            rate.Id,
            rate.LaborRoleId,
            LaborRoleName: null,
            rate.HourlyRate,
            rate.Currency,
            rate.ValidFrom,
            rate.ValidTo,
            rate.Notes,
            rate.CreatedAt);
    }
}
