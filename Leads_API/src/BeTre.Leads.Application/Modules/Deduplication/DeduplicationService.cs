using System.Security.Cryptography;
using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Leads;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Deduplication;

public sealed class DeduplicationService : IDeduplicationService
{
    private readonly IDeduplicationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<MergeRequest> _mergeValidator;

    public DeduplicationService(
        IDeduplicationRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<MergeRequest> mergeValidator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _mergeValidator = mergeValidator;
    }

    public async Task<DuplicateCandidatesResponse?> GetLeadDuplicatesAsync(Guid leadId, CancellationToken ct)
    {
        var lead = await _repo.GetLeadAsync(leadId, tracking: false, ct);
        if (lead is null)
            return null;

        return new DuplicateCandidatesResponse(leadId, "Lead", await _repo.FindLeadDuplicatesAsync(LeadIdentity.Of(lead), ct));
    }

    public async Task<DuplicateCandidatesResponse?> GetCompanyDuplicatesAsync(Guid companyId, CancellationToken ct)
    {
        var company = await _repo.GetCompanyAsync(companyId, tracking: false, ct);
        if (company is null)
            return null;

        return new DuplicateCandidatesResponse(companyId, "Company", await _repo.FindCompanyDuplicatesAsync(CompanyIdentity.Of(company), ct));
    }

    public async Task<DuplicateCandidatesResponse?> GetContactDuplicatesAsync(Guid contactId, CancellationToken ct)
    {
        var contact = await _repo.GetContactAsync(contactId, tracking: false, ct);
        if (contact is null)
            return null;

        return new DuplicateCandidatesResponse(contactId, "Contact", await _repo.FindContactDuplicatesAsync(ContactIdentity.Of(contact), ct));
    }

    public Task<MergeResult?> MergeLeadAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        return ExecuteMergeAsync("Lead", AuditActions.LeadMerge, winnerId, request, MergeLeadCoreAsync, ct);
    }

    public Task<MergeResult?> MergeCompanyAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        return ExecuteMergeAsync("Company", AuditActions.CompanyMerge, winnerId, request, MergeCompanyCoreAsync, ct);
    }

    public Task<MergeResult?> MergeContactAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        return ExecuteMergeAsync("Contact", AuditActions.ContactMerge, winnerId, request, MergeContactCoreAsync, ct);
    }

    public async Task<DuplicateCandidatesResponse> PreflightLeadAsync(
        LeadPreflightRequest request,
        CancellationToken ct)
    {
        var candidates = await _repo.FindLeadDuplicatesAsync(
            new LeadIdentity(request.excludeId, request.email, request.phone, request.name, request.company),
            ct);

        return new DuplicateCandidatesResponse(request.excludeId ?? Guid.Empty, "Lead", candidates);
    }

    public async Task<DuplicateCandidatesResponse> PreflightCompanyAsync(
        CompanyPreflightRequest request,
        CancellationToken ct)
    {
        var candidates = await _repo.FindCompanyDuplicatesAsync(
            new CompanyIdentity(request.excludeId, request.cnpj, request.name, request.tradeName, request.website),
            ct);

        return new DuplicateCandidatesResponse(request.excludeId ?? Guid.Empty, "Company", candidates);
    }

    public async Task<DuplicateCandidatesResponse> PreflightContactAsync(
        ContactPreflightRequest request,
        CancellationToken ct)
    {
        if (request.companyId == Guid.Empty)
            throw new ValidationException("CompanyId e obrigatorio: contato duplicado so faz sentido dentro da mesma empresa.");

        var candidates = await _repo.FindContactDuplicatesAsync(
            new ContactIdentity(request.excludeId, request.companyId, request.email, request.phone, request.whatsApp, request.name),
            ct);

        return new DuplicateCandidatesResponse(request.excludeId ?? Guid.Empty, "Contact", candidates);
    }

    public async Task<LeadConversionSuggestions?> GetLeadConversionSuggestionsAsync(
        Guid leadId,
        CancellationToken ct)
    {
        var lead = await _repo.GetLeadAsync(leadId, tracking: false, ct);
        if (lead is null)
            return null;

        var companies = await _repo.FindCompanyDuplicatesAsync(
            new CompanyIdentity(
                ExcludeId: null,
                Cnpj: null,
                Name: lead.Company,
                TradeName: null,
                Website: lead.Email.Value),
            ct);

        var contacts = new List<DuplicateCandidateDto>();
        foreach (var company in companies)
        {
            contacts.AddRange(await _repo.FindContactDuplicatesAsync(
                new ContactIdentity(
                    ExcludeId: null,
                    CompanyId: company.Id,
                    Email: lead.Email.Value,
                    Phone: lead.Phone,
                    WhatsApp: null,
                    Name: lead.Name),
                ct));
        }

        return new LeadConversionSuggestions(leadId, companies, contacts);
    }

    public Task<MergePreviewResult?> PreviewLeadMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct) =>
        PreviewAsync("Lead", winnerId, request, PreviewLeadAsync, ct);

    public Task<MergePreviewResult?> PreviewCompanyMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct) =>
        PreviewAsync("Company", winnerId, request, PreviewCompanyAsync, ct);

    public Task<MergePreviewResult?> PreviewContactMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct) =>
        PreviewAsync("Contact", winnerId, request, PreviewContactAsync, ct);

    private async Task<MergePreviewResult?> PreviewAsync(
        string entityType,
        Guid winnerId,
        MergeRequest request,
        Func<Guid, MergeRequest, CancellationToken, Task<MergePreviewResult?>> build,
        CancellationToken ct)
    {
        await _mergeValidator.ValidateAndThrowAsync(request, ct);
        EnsureDistinctIds(winnerId, request.loserId);

        return await build(winnerId, request, ct);
    }

    private async Task<MergePreviewResult?> PreviewLeadAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetLeadAsync(winnerId, tracking: false, ct);
        var loser = await _repo.GetLeadAsync(request.loserId, tracking: false, ct);
        if (winner is null || loser is null)
            return null;

        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var fields = new[]
        {
            Preview("name", winner.Name, loser.Name, strategies),
            Preview("email", winner.Email.Value, loser.Email.Value, strategies),
            Preview("phone", winner.Phone, loser.Phone, strategies),
            Preview("company", winner.Company, loser.Company, strategies),
        };

        return new MergePreviewResult(
            "Lead",
            winner.Id,
            loser.Id,
            winner.Name,
            loser.Name,
            [.. fields],
            await _repo.CountLeadRelationshipsAsync(loser.Id, ct),
            Blockers: [],
            PreviewToken: Fingerprint(winner.RowVersion, loser.RowVersion));
    }

    private async Task<MergePreviewResult?> PreviewCompanyAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetCompanyAsync(winnerId, tracking: false, ct);
        var loser = await _repo.GetCompanyAsync(request.loserId, tracking: false, ct);
        if (winner is null || loser is null)
            return null;

        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var fields = new[]
        {
            Preview("name", winner.Name, loser.Name, strategies),
            Preview("tradeName", winner.TradeName, loser.TradeName, strategies),
            Preview("cnpj", winner.Cnpj, loser.Cnpj, strategies),
            Preview("notes", winner.Notes, loser.Notes, strategies),
        };

        return new MergePreviewResult(
            "Company",
            winner.Id,
            loser.Id,
            winner.Name,
            loser.Name,
            [.. fields],
            await _repo.CountCompanyRelationshipsAsync(loser.Id, ct),
            Blockers: [],
            PreviewToken: Fingerprint(winner.RowVersion, loser.RowVersion));
    }

    private async Task<MergePreviewResult?> PreviewContactAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetContactAsync(winnerId, tracking: false, ct);
        var loser = await _repo.GetContactAsync(request.loserId, tracking: false, ct);
        if (winner is null || loser is null)
            return null;

        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var fields = new[]
        {
            Preview("name", winner.Name, loser.Name, strategies),
            Preview("email", winner.Email, loser.Email, strategies),
            Preview("phone", winner.Phone, loser.Phone, strategies),
            Preview("whatsApp", winner.WhatsApp, loser.WhatsApp, strategies),
        };

        var blockers = winner.CompanyId == loser.CompanyId
            ? Array.Empty<string>()
            : ["Contatos de empresas diferentes não podem ser unificados."];

        return new MergePreviewResult(
            "Contact",
            winner.Id,
            loser.Id,
            winner.Name,
            loser.Name,
            [.. fields],
            await _repo.CountContactRelationshipsAsync(loser.Id, ct),
            blockers,
            Fingerprint(winner.RowVersion, loser.RowVersion));
    }

    private static MergeFieldPreview Preview(
        string field,
        string? winnerValue,
        string? loserValue,
        IReadOnlyDictionary<string, string> strategies)
    {
        var strategy = strategies.TryGetValue(field, out var configured) ? configured : "preferNonEmpty";
        var applied = new List<string>();
        var resulting = Choose(field, winnerValue, loserValue, strategies, applied);

        return new MergeFieldPreview(
            field,
            winnerValue,
            loserValue,
            strategy,
            resulting,
            WouldChangeWinner: applied.Count > 0);
    }

    private static string Fingerprint(byte[] winnerRowVersion, byte[] loserRowVersion) =>
        Convert.ToHexString(SHA256.HashData([.. winnerRowVersion, .. loserRowVersion]))[..32];

    private static void EnsurePreviewIsCurrent(string? previewToken, byte[] winnerRowVersion, byte[] loserRowVersion)
    {
        if (string.IsNullOrWhiteSpace(previewToken))
            return;

        if (!string.Equals(previewToken, Fingerprint(winnerRowVersion, loserRowVersion), StringComparison.Ordinal))
        {
            throw new ConflictException(
                "Um dos registros mudou depois do preview. Revise o impacto novamente antes de confirmar.",
                "merge_preview_stale");
        }
    }

    private static void EnsureDistinctIds(Guid winnerId, Guid loserId)
    {
        if (winnerId == Guid.Empty)
            throw new ValidationException("WinnerId e obrigatorio.");

        if (winnerId == loserId)
            throw new ValidationException("WinnerId e LoserId nao podem ser iguais.");
    }

    private async Task<MergeResult?> ExecuteMergeAsync(
        string entityType,
        string auditAction,
        Guid winnerId,
        MergeRequest request,
        Func<Guid, MergeRequest, CancellationToken, Task<MergeResult?>> operation,
        CancellationToken ct)
    {
        await _mergeValidator.ValidateAndThrowAsync(request, ct);
        EnsureDistinctIds(winnerId, request.loserId);

        return await _uow.ExecuteInTransactionAsync(async txCt =>
        {
            var result = await operation(winnerId, request, txCt);
            if (result is null)
                return null;

            await _uow.CommitAsync(txCt);
            await _audit.WriteAsync(new AuditWriteRequest(
                Action: auditAction,
                EntityType: entityType,
                EntityId: winnerId.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    result.WinnerId,
                    result.LoserId,
                    result.UpdatedFields,
                    result.ReassignedRelationships,
                    request.notes
                })), txCt);

            return result;
        }, ct);
    }

    private async Task<MergeResult?> MergeLeadCoreAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetLeadAsync(winnerId, tracking: true, ct);
        var loser = await _repo.GetLeadAsync(request.loserId, tracking: true, ct);
        if (winner is null || loser is null)
            return null;

        EnsurePreviewIsCurrent(request.previewToken, winner.RowVersion, loser.RowVersion);

        var updated = new List<string>();
        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var name = Choose("name", winner.Name, loser.Name, strategies, updated);
        var email = Choose("email", winner.Email.Value, loser.Email.Value, strategies, updated);
        var phone = Choose("phone", winner.Phone, loser.Phone, strategies, updated);
        var company = Choose("company", winner.Company, loser.Company, strategies, updated);

        winner.UpdateAdminData(
            name,
            email,
            winner.Message,
            winner.Consent.Accepted,
            winner.Consent.Version,
            phone,
            company,
            winner.Subject,
            winner.Service,
            winner.Source,
            winner.Lang,
            winner.UtmSource,
            winner.UtmMedium,
            winner.UtmCampaign,
            winner.UtmTerm,
            winner.UtmContent,
            winner.PagePath,
            winner.PageReferrer);

        if (winner.OwnerUserId is null && loser.OwnerUserId is Guid ownerUserId)
            winner.AssignOwner(ownerUserId);

        winner.AdoptQualificationFrom(loser);

        var relationships = await _repo.ReassignLeadRelationshipsAsync(loser.Id, winner.Id, ct);
        loser.SoftDelete();

        return BuildResult("Lead", winner.Id, loser.Id, updated, relationships);
    }

    private async Task<MergeResult?> MergeCompanyCoreAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetCompanyAsync(winnerId, tracking: true, ct);
        var loser = await _repo.GetCompanyAsync(request.loserId, tracking: true, ct);
        if (winner is null || loser is null)
            return null;

        EnsurePreviewIsCurrent(request.previewToken, winner.RowVersion, loser.RowVersion);

        var updated = new List<string>();
        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var name = Choose("name", winner.Name, loser.Name, strategies, updated);
        var tradeName = Choose("tradeName", winner.TradeName, loser.TradeName, strategies, updated);
        var cnpj = Choose("cnpj", winner.Cnpj, loser.Cnpj, strategies, updated);
        var notes = Choose("notes", winner.Notes, loser.Notes, strategies, updated);

        var relationships = await _repo.ReassignCompanyRelationshipsAsync(loser.Id, winner.Id, ct);
        loser.SoftDelete();

        winner.Update(
            name,
            tradeName,
            cnpj,
            winner.Website,
            winner.Industry,
            winner.SizeRange,
            notes,
            winner.OwnerUserId ?? loser.OwnerUserId);

        return BuildResult("Company", winner.Id, loser.Id, updated, relationships);
    }

    private async Task<MergeResult?> MergeContactCoreAsync(Guid winnerId, MergeRequest request, CancellationToken ct)
    {
        var winner = await _repo.GetContactAsync(winnerId, tracking: true, ct);
        var loser = await _repo.GetContactAsync(request.loserId, tracking: true, ct);
        if (winner is null || loser is null)
            return null;

        EnsurePreviewIsCurrent(request.previewToken, winner.RowVersion, loser.RowVersion);

        if (winner.CompanyId != loser.CompanyId)
            throw new ValidationException("Contacts devem pertencer a mesma Company para merge.");

        var updated = new List<string>();
        var strategies = request.fieldStrategy ?? new Dictionary<string, string>();

        var name = Choose("name", winner.Name, loser.Name, strategies, updated);
        var email = Choose("email", winner.Email, loser.Email, strategies, updated);
        var phone = Choose("phone", winner.Phone, loser.Phone, strategies, updated);
        var whatsApp = Choose("whatsApp", winner.WhatsApp, loser.WhatsApp, strategies, updated);
        var notes = Choose("notes", winner.Notes, loser.Notes, strategies, updated);

        var relationships = await _repo.ReassignContactRelationshipsAsync(loser.Id, winner.Id, ct);
        loser.SoftDelete();

        winner.Update(
            winner.CompanyId,
            name,
            email,
            phone,
            whatsApp,
            winner.Title,
            winner.IsPrimary || loser.IsPrimary,
            notes,
            winner.OwnerUserId ?? loser.OwnerUserId);

        return BuildResult("Contact", winner.Id, loser.Id, updated, relationships);
    }

    private static MergeResult BuildResult(
        string entityType,
        Guid winnerId,
        Guid loserId,
        IReadOnlyCollection<string> updatedFields,
        IReadOnlyDictionary<string, int> relationships)
    {
        return new MergeResult(entityType, winnerId, loserId, updatedFields, relationships, DateTime.UtcNow);
    }

    private static string Choose(
        string field,
        string? winnerValue,
        string? loserValue,
        IReadOnlyDictionary<string, string> strategies,
        ICollection<string> updatedFields)
    {
        var strategy = strategies.TryGetValue(field, out var configured) ? configured : "preferNonEmpty";
        var chosen = strategy.ToLowerInvariant() switch
        {
            "loser" => loserValue,
            "winner" => winnerValue,
            _ => string.IsNullOrWhiteSpace(winnerValue) ? loserValue : winnerValue
        };

        chosen ??= "";
        if (!string.Equals(chosen, winnerValue, StringComparison.Ordinal))
            updatedFields.Add(field);

        return chosen;
    }
}
