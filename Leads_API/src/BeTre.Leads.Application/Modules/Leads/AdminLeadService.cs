using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Application.Modules.Contacts.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Leads.Scoring;
using BeTre.Leads.Application.Modules.Leads.Scoring;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Opportunities;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Leads;

public sealed class AdminLeadService : IAdminLeadService
{
    private readonly ILeadRepository _repo;
    private readonly ICompanyRepository _companyRepo;
    private readonly IContactRepository _contactRepo;
    private readonly IOpportunityStageRepository _stageRepo;
    private readonly IOpportunityRepository _opportunityRepo;
    private readonly ICommercialSourceRepository _sources;
    private readonly ILeadScoringService _scoring;
    private readonly ICommercialReasonRepository<LeadDisqualificationReason> _disqualificationReasons;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IValidator<LeadAdminUpsertRequest> _upsertValidator;
    private readonly IValidator<LeadAssignOwnerRequest> _assignValidator;
    private readonly IValidator<LeadDiscardRequest> _discardValidator;
    private readonly IValidator<LeadQualifyRequest> _qualifyValidator;
    private readonly IValidator<LeadConvertRequest> _convertValidator;

    public AdminLeadService(
        ILeadRepository repo,
        ICompanyRepository companyRepo,
        IContactRepository contactRepo,
        IOpportunityStageRepository stageRepo,
        IOpportunityRepository opportunityRepo,
        ICommercialSourceRepository sources,
        ILeadScoringService scoring,
        ICommercialReasonRepository<LeadDisqualificationReason> disqualificationReasons,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        INotificationDispatcher dispatcher,
        IValidator<LeadAdminUpsertRequest> upsertValidator,
        IValidator<LeadAssignOwnerRequest> assignValidator,
        IValidator<LeadDiscardRequest> discardValidator,
        IValidator<LeadQualifyRequest> qualifyValidator,
        IValidator<LeadConvertRequest> convertValidator)
    {
        _repo = repo;
        _companyRepo = companyRepo;
        _contactRepo = contactRepo;
        _stageRepo = stageRepo;
        _opportunityRepo = opportunityRepo;
        _sources = sources;
        _scoring = scoring;
        _disqualificationReasons = disqualificationReasons;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _dispatcher = dispatcher;
        _upsertValidator = upsertValidator;
        _assignValidator = assignValidator;
        _discardValidator = discardValidator;
        _qualifyValidator = qualifyValidator;
        _convertValidator = convertValidator;
    }

    public Task<PagedResult<LeadAdminListItem>> SearchAsync(LeadAdminQueryRequest request, CancellationToken ct)
    {

        if (request.unassigned == true && request.ownerId is not null)
            throw new DomainException("Escolha entre filtrar por responsavel e listar os leads sem responsavel.");

        if (request.staleForDays is <= 0)
            throw new DomainException("O periodo sem interacao deve ser de pelo menos um dia.");

        return _repo.SearchAdminAsync(request, ct);
    }

    public async Task<LeadAdminDetails?> GetByIdAsync(Guid id, bool includeSensitive, bool canReadSensitive, CancellationToken ct)
    {
        var lead = await _repo.GetByIdAsync(id, tracking: false, ct);
        if (lead is null)
            return null;

        var exposeSensitive = includeSensitive && canReadSensitive;
        if (exposeSensitive)
        {
            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.LeadSensitiveRead,
                EntityType: "Lead",
                EntityId: lead.Id.ToString(),
                MetadataJson: """{"includeSensitive":true}"""), ct);
        }

        return MapDetails(lead, exposeSensitive);
    }

    public async Task<LeadAdminDetails> CreateAsync(LeadAdminUpsertRequest request, CancellationToken ct)
    {
        await _upsertValidator.ValidateAndThrowAsync(request, ct);
        await EnsureOwnerExistsAsync(request.ownerUserId, ct);
        await EnsureSourceIsUsableAsync(request.sourceId, ct);

        var lead = Lead.Create(new LeadCreateParams(
            Name: request.name,
            Email: request.email,
            Message: request.message,
            ConsentAccepted: request.consentAccepted,
            ConsentVersion: request.consentVersion,
            Phone: request.phone,
            Company: request.company,
            Subject: request.subject,
            Service: request.service,
            Source: request.source,
            Lang: request.lang,
            UtmSource: request.utmSource,
            UtmMedium: request.utmMedium,
            UtmCampaign: request.utmCampaign,
            UtmTerm: request.utmTerm,
            UtmContent: request.utmContent,
            PagePath: request.pagePath,
            PageReferrer: request.pageReferrer,
            ClientIp: null,
            ClientUserAgent: null,
            CaptchaProvider: "admin-manual",
            CaptchaScore: null,
            SpamScore: null));

        if (request.ownerUserId is Guid ownerUserId)
            lead.AssignOwner(ownerUserId);

        lead.AssignSource(request.sourceId);

        await _scoring.RescoreAsync(lead, ct);

        await _repo.AddAsync(lead, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadCreate,
            EntityType: "Lead",
            EntityId: lead.Id.ToString(),
            MetadataJson: JsonSerializer.Serialize(new { origin = "admin" })), ct);

        await RecordLeadEventAsync(lead, TimelineEventTypes.LeadCreated, "Lead criado",
            lead.Company ?? lead.Email.Value, "created", ct);

        await RecordDuplicateAcknowledgementAsync(lead.Id, request.acknowledgedDuplicateOf, ct);

        return MapDetails(lead, includeSensitive: false);
    }

    public async Task<LeadAdminDetails?> UpdateAsync(Guid id, LeadAdminUpsertRequest request, CancellationToken ct)
    {
        await _upsertValidator.ValidateAndThrowAsync(request, ct);
        await EnsureOwnerExistsAsync(request.ownerUserId, ct);

        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return null;

        ConcurrencyGuard.EnsureMatches(request.rowVersion, lead.RowVersion);

        lead.UpdateAdminData(
            request.name,
            request.email,
            request.message,
            request.consentAccepted,
            request.consentVersion,
            request.phone,
            request.company,
            request.subject,
            request.service,
            request.source,
            request.lang,
            request.utmSource,
            request.utmMedium,
            request.utmCampaign,
            request.utmTerm,
            request.utmContent,
            request.pagePath,
            request.pageReferrer);

        if (request.ownerUserId is Guid ownerUserId)
            lead.AssignOwner(ownerUserId);

        if (request.sourceId != lead.SourceId)
        {
            await EnsureSourceIsUsableAsync(request.sourceId, ct);
            lead.AssignSource(request.sourceId);
        }

        await _scoring.RescoreAsync(lead, ct);

        await _uow.CommitAsync(ct);
        await RecordDuplicateAcknowledgementAsync(lead.Id, request.acknowledgedDuplicateOf, ct);

        return MapDetails(lead, includeSensitive: false);
    }

    private async Task RecordDuplicateAcknowledgementAsync(
        Guid leadId,
        Guid? acknowledgedDuplicateOf,
        CancellationToken ct)
    {
        if (acknowledgedDuplicateOf is not Guid duplicateId || duplicateId == Guid.Empty || duplicateId == leadId)
            return;

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadDuplicateAcknowledged,
            EntityType: "Lead",
            EntityId: leadId.ToString(),
            MetadataJson: JsonSerializer.Serialize(new { acknowledgedDuplicateOf = duplicateId })), ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return false;

        var oldValues = JsonSerializer.Serialize(new { lead.Id, lead.Status, lead.OwnerUserId });
        _repo.Delete(lead);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadDelete,
            EntityType: "Lead",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);

        return true;
    }

    public async Task<LeadAdminDetails?> AssignOwnerAsync(Guid id, LeadAssignOwnerRequest request, CancellationToken ct)
    {
        await _assignValidator.ValidateAndThrowAsync(request, ct);
        await EnsureOwnerExistsAsync(request.ownerUserId, ct);

        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return null;

        var oldOwner = lead.OwnerUserId;
        lead.AssignOwner(request.ownerUserId);

        if (oldOwner != lead.OwnerUserId)
        {
            await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
                request.ownerUserId,
                NotificationCatalog.LeadAssigned,
                "Lead atribuido a voce",
                $"O lead \"{lead.Name}\" agora e sua responsabilidade.",
                lead.Id,
                Discriminator: request.ownerUserId.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    leadId = lead.Id,
                    previousOwnerUserId = oldOwner
                })), ct);
        }

        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadAssignOwner,
            EntityType: "Lead",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { ownerUserId = oldOwner }),
            NewValuesJson: JsonSerializer.Serialize(new { ownerUserId = lead.OwnerUserId })), ct);

        await RecordLeadEventAsync(lead, TimelineEventTypes.LeadAssigned, "Responsavel do lead alterado",
            null, $"assigned:{lead.OwnerUserId}", ct);

        return MapDetails(lead, includeSensitive: false);
    }

    public async Task<LeadAdminDetails?> MarkProcessedAsync(Guid id, CancellationToken ct)
    {
        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return null;

        var oldStatus = lead.Status;
        lead.MarkProcessed();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadMarkProcessed,
            EntityType: "Lead",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { status = oldStatus }),
            NewValuesJson: JsonSerializer.Serialize(new { status = lead.Status })), ct);

        await RecordLeadEventAsync(lead, TimelineEventTypes.LeadProcessed, "Lead processado",
            null, "processed", ct);

        return MapDetails(lead, includeSensitive: false);
    }

    public async Task<LeadAdminDetails?> DiscardAsync(Guid id, LeadDiscardRequest request, CancellationToken ct)
    {
        await _discardValidator.ValidateAndThrowAsync(request, ct);

        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return null;

        if (!await _disqualificationReasons.ActiveExistsAsync(request.disqualificationReasonId, ct))
            throw new ValidationException("Motivo de desqualificacao nao encontrado ou inativo.");

        var oldStatus = lead.Status;
        lead.Discard(request.disqualificationReasonId, request.reason);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadDiscard,
            EntityType: "Lead",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { status = oldStatus }),
            NewValuesJson: JsonSerializer.Serialize(new
            {
                status = lead.Status,
                lead.DisqualificationReasonId,
                lead.DiscardReason
            })), ct);

        await RecordLeadEventAsync(lead, TimelineEventTypes.LeadDiscarded, "Lead descartado",
            lead.DiscardReason, "discarded", ct);

        return MapDetails(lead, includeSensitive: false);
    }

    public async Task<LeadQualificationResponse?> QualifyAsync(
        Guid id,
        Guid actorUserId,
        LeadQualifyRequest request,
        CancellationToken ct)
    {
        await _qualifyValidator.ValidateAndThrowAsync(request, ct);

        var result = await ConvertAsync(id, actorUserId, new LeadConvertRequest(
            company: request.company,
            contact: request.contact,
            ownerUserId: request.ownerUserId,
            createOpportunity: true,
            opportunity: new LeadConvertOpportunityRequest(
                title: request.opportunity.title,
                stageId: request.opportunity.stageId,
                expectedValue: request.opportunity.expectedValue,
                probability: request.opportunity.probability)), ct);

        if (result is null)
            return null;

        return new LeadQualificationResponse(
            result.LeadId,
            result.CompanyId,
            result.ContactId,

            result.OpportunityId ?? Guid.Empty,
            result.ConvertedAt,
            result.Status);
    }

    public async Task<LeadConversionResult?> ConvertAsync(
        Guid id,
        Guid actorUserId,
        LeadConvertRequest request,
        CancellationToken ct)
    {
        await _convertValidator.ValidateAndThrowAsync(request, ct);

        if (actorUserId == Guid.Empty)
            throw new ValidationException("ActorUserId inválido.");

        return await _uow.ExecuteInTransactionAsync(async txCt =>
        {
            var lead = await _repo.GetByIdAsync(id, tracking: true, txCt);
            if (lead is null)
                return null;

            if (lead.QualifiedAt is not null ||
                lead.ConvertedCompanyId is not null ||
                lead.ConvertedContactId is not null ||
                lead.ConvertedOpportunityId is not null)
            {
                throw new ConflictException("Lead já convertido.", "lead_already_qualified");
            }

            if (lead.Status == LeadStatus.Discarded)
                throw new ValidationException("Lead descartado não pode ser convertido.");

            var ownerUserId = request.ownerUserId ?? lead.OwnerUserId;
            await EnsureOwnerExistsAsync(ownerUserId, txCt);

            var companyCreated = request.company.companyId is null;
            var contactCreated = request.contact.contactId is null;

            var company = await ResolveCompanyAsync(lead, request.company, ownerUserId, txCt);
            var contact = await ResolveContactAsync(lead, request.contact, company.Id, ownerUserId, txCt);

            Guid? opportunityId = null;
            Guid? stageId = null;

            var sourceId = request.opportunity?.sourceId ?? lead.SourceId;

            if (request.createOpportunity)
            {
                var terms = request.opportunity
                    ?? throw new ValidationException("Informe os dados da oportunidade ou envie createOpportunity=false.");

                stageId = await ResolveStageIdAsync(terms.stageId, txCt);

                if (terms.sourceId is Guid overriddenSource)
                    await EnsureSourceIsUsableAsync(overriddenSource, txCt);

                var opportunity = Opportunity.Create(
                    terms.title,
                    company.Id,
                    contact.Id,
                    ownerUserId,
                    terms.categoryId,
                    stageId.Value,
                    terms.expectedValue,
                    terms.revenueRecurrence,
                    terms.probability,
                    terms.expectedCloseDate);

                opportunity.RegisterOrigin(sourceId, lead.Id);

                await _opportunityRepo.AddAsync(opportunity, txCt);
                opportunityId = opportunity.Id;
            }

            var oldValues = JsonSerializer.Serialize(new
            {
                lead.Status,
                lead.QualifiedAt,
                lead.QualifiedByUserId,
                lead.ConvertedCompanyId,
                lead.ConvertedContactId,
                lead.ConvertedOpportunityId
            });

            var convertedAt = DateTime.UtcNow;
            lead.MarkQualified(actorUserId, company.Id, contact.Id, opportunityId, convertedAt);
            await _uow.CommitAsync(txCt);

            var status = opportunityId is null
                ? "Lead converted to company and contact, with no opportunity."
                : "Lead qualified and converted to company, contact and opportunity.";

            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.LeadQualify,
                EntityType: "Lead",
                EntityId: lead.Id.ToString(),
                OldValuesJson: oldValues,
                NewValuesJson: JsonSerializer.Serialize(new
                {
                    lead.Status,
                    lead.QualifiedAt,
                    lead.QualifiedByUserId,
                    lead.ConvertedCompanyId,
                    lead.ConvertedContactId,
                    lead.ConvertedOpportunityId
                }),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    leadId = lead.Id,
                    companyId = company.Id,
                    contactId = contact.Id,
                    opportunityId,
                    stageId,
                    ownerUserId,
                    companyCreated,
                    contactCreated,
                    createOpportunity = request.createOpportunity,
                    sourceId
                })), txCt);

            await _timeline.RecordAsync(new TimelineAppendRequest(
                TimelineEntityTypes.Lead,
                lead.Id,
                TimelineEventTypes.LeadConverted,
                "Lead convertido",
                Summary: opportunityId is null
                    ? "Empresa e contato criados; sem oportunidade."
                    : "Empresa, contato e oportunidade criados.",
                OccurredAt: convertedAt,
                ActorUserId: actorUserId,
                LeadId: lead.Id,
                CompanyId: company.Id,
                ContactId: contact.Id,
                OpportunityId: opportunityId,
                Metadata: new Dictionary<string, string?>
                {
                    ["companyCreated"] = companyCreated.ToString(),
                    ["contactCreated"] = contactCreated.ToString(),
                    ["opportunityId"] = opportunityId?.ToString()
                },
                SourceEventId: $"lead-converted:{lead.Id}"), txCt);

            return new LeadConversionResult(
                lead.Id,
                company.Id,
                contact.Id,
                opportunityId,
                companyCreated,
                contactCreated,
                convertedAt,
                status,
                ConvertedByUserId: actorUserId,
                OwnerUserId: ownerUserId,
                SourceId: opportunityId is null ? lead.SourceId : sourceId,
                Context: new LeadConversionContext(
                    SourceText: lead.Source,
                    Service: lead.Service,
                    Subject: lead.Subject,
                    Message: lead.Message,
                    UtmSource: lead.UtmSource,
                    UtmMedium: lead.UtmMedium,
                    UtmCampaign: lead.UtmCampaign,
                    UtmTerm: lead.UtmTerm,
                    UtmContent: lead.UtmContent,
                    PagePath: lead.PagePath,
                    PageReferrer: lead.PageReferrer,
                    Score: lead.Score,
                    Priority: lead.Priority,
                    CapturedAt: lead.CreatedAt));
        }, ct);
    }

    private async Task<Company> ResolveCompanyAsync(Lead lead, LeadQualifyCompanyRequest request, Guid? ownerUserId, CancellationToken ct)
    {
        if (request.companyId is Guid companyId)
        {
            var existing = await _companyRepo.GetByIdAsync(companyId, tracking: true, ct);
            if (existing is null)
                throw new ValidationException("CompanyId não encontrado.");

            return existing;
        }

        var name = FirstNonEmpty(lead.Company, request.name);
        if (name is null)
            throw new ValidationException("Company.name é obrigatório quando o lead não possui Company.");

        var company = Company.Create(
            name,
            tradeName: null,
            cnpj: null,
            website: null,
            industry: null,
            sizeRange: null,
            notes: $"Converted from lead {lead.Id}",
            ownerUserId);

        await _companyRepo.AddAsync(company, ct);
        return company;
    }

    private async Task<Contact> ResolveContactAsync(Lead lead, LeadQualifyContactRequest request, Guid companyId, Guid? ownerUserId, CancellationToken ct)
    {
        if (request.contactId is Guid contactId)
        {
            var existing = await _contactRepo.GetByIdAsync(contactId, tracking: true, ct);
            if (existing is null)
                throw new ValidationException("ContactId não encontrado.");

            if (existing.CompanyId != companyId)
                throw new ValidationException("ContactId não pertence à Company informada.");

            return existing;
        }

        var name = FirstNonEmpty(request.name, lead.Name);
        var email = FirstNonEmpty(request.email, lead.Email.Value);

        if (!string.IsNullOrWhiteSpace(email))
        {
            var normalizedEmail = Contact.NormalizeEmail(email);
            if (normalizedEmail is not null && await _contactRepo.EmailExistsAsync(companyId, normalizedEmail, exceptId: null, ct))
                throw new ValidationException("Email já cadastrado para esta empresa.");
        }

        var contact = Contact.Create(
            companyId,
            name!,
            email,
            phone: lead.Phone,
            whatsApp: lead.Phone,
            title: null,
            isPrimary: true,
            notes: $"Converted from lead {lead.Id}",
            ownerUserId);

        await _contactRepo.ClearPrimaryAsync(companyId, exceptId: null, ct);
        await _contactRepo.AddAsync(contact, ct);
        return contact;
    }

    private async Task<Guid> ResolveStageIdAsync(Guid? requestedStageId, CancellationToken ct)
    {
        if (requestedStageId is Guid stageId)
        {
            if (!await _stageRepo.ActiveExistsAsync(stageId, ct))
                throw new ValidationException("StageId não encontrado ou inativo.");

            return stageId;
        }

        var defaultStage = await _stageRepo.GetDefaultActiveAsync(ct);
        if (defaultStage is null)
            throw new ValidationException("Nenhum stage ativo disponível.");

        return defaultStage.Id;
    }

    private async Task EnsureSourceIsUsableAsync(Guid? sourceId, CancellationToken ct)
    {
        if (sourceId is not Guid value)
            return;

        if (!await _sources.ActiveExistsAsync(value, ct))
            throw new ValidationException("Origem comercial nao encontrada ou inativa.");
    }

    private async Task EnsureOwnerExistsAsync(Guid? ownerUserId, CancellationToken ct)
    {
        if (ownerUserId is not Guid value)
            return;

        if (!await _repo.UserExistsAsync(value, ct))
            throw new ValidationException("OwnerUserId não encontrado.");
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        return values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();
    }

    public async Task<LeadAdminDetails?> SetPriorityAsync(
        Guid id,
        LeadPriorityRequest request,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(request.priority))
            throw new ValidationException("Prioridade invalida.");

        var lead = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (lead is null)
            return null;

        var previous = lead.Priority;
        if (previous == request.priority)
            return MapDetails(lead, includeSensitive: false);

        lead.SetPriority(request.priority);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadPriorityChange,
            EntityType: "Lead",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { priority = previous.ToString() }),
            NewValuesJson: JsonSerializer.Serialize(new { priority = lead.Priority.ToString() })), ct);

        return MapDetails(lead, includeSensitive: false);
    }

    public async Task<LeadScoreExplanation?> ExplainScoreAsync(Guid id, CancellationToken ct)
    {
        var lead = await _repo.GetByIdAsync(id, tracking: false, ct);
        if (lead is null)
            return null;

        var score = await _scoring.ExplainAsync(lead, ct);

        return new LeadScoreExplanation(
            LeadId: lead.Id,
            Total: score.Total,
            MaxTotal: LeadScore.MaxTotal,
            Version: LeadScoringPolicy.Version,
            CalculatedAt: lead.ScoreUpdatedAt,
            Components: [.. score.Components.Select(component => new LeadScoreComponentDto(
                component.Component,
                component.Points,
                component.MaxPoints,
                component.Reason))]);
    }

    public async Task<LeadRescoreResult> RescoreOutdatedAsync(int limit, CancellationToken ct)
    {
        var batch = Math.Clamp(limit, 1, 500);
        var pending = await _repo.ListForRescoreAsync(LeadScoringPolicy.Version, batch, ct);

        foreach (var lead in pending)
            await _scoring.RescoreAsync(lead, ct);

        if (pending.Count > 0)
            await _uow.CommitAsync(ct);

        var remaining = await _repo.CountForRescoreAsync(LeadScoringPolicy.Version, ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadRescore,
            EntityType: "Lead",
            EntityId: null,
            MetadataJson: JsonSerializer.Serialize(new
            {
                rescored = pending.Count,
                remaining,
                version = LeadScoringPolicy.Version,
            })), ct);

        return new LeadRescoreResult(pending.Count, remaining, LeadScoringPolicy.Version);
    }

    public Task<IReadOnlyList<LeadAdminListItem>> FindConvertedIntoAsync(
        Guid? companyId,
        Guid? contactId,
        Guid? opportunityId,
        CancellationToken ct)
    {
        if (companyId is null && contactId is null && opportunityId is null)
            throw new ValidationException("Informe companyId, contactId ou opportunityId.");

        return _repo.FindConvertedIntoAsync(companyId, contactId, opportunityId, ct);
    }

    private static LeadAdminDetails MapDetails(Lead lead, bool includeSensitive)
    {
        return new LeadAdminDetails(
            Id: lead.Id,
            Name: lead.Name,
            Email: lead.Email.Value,
            Message: lead.Message,
            ConsentAccepted: lead.Consent.Accepted,
            ConsentVersion: lead.Consent.Version,
            ConsentTimestamp: lead.Consent.Timestamp,
            Phone: lead.Phone,
            Company: lead.Company,
            Subject: lead.Subject,
            Service: lead.Service,
            Source: lead.Source,
            SourceId: lead.SourceId,
            Lang: lead.Lang,
            UtmSource: lead.UtmSource,
            UtmMedium: lead.UtmMedium,
            UtmCampaign: lead.UtmCampaign,
            UtmTerm: lead.UtmTerm,
            UtmContent: lead.UtmContent,
            PagePath: lead.PagePath,
            PageReferrer: lead.PageReferrer,
            CaptchaProvider: lead.CaptchaProvider,
            CaptchaScore: lead.CaptchaScore,
            SpamScore: lead.SpamScore,
            Status: lead.Status,
            Priority: lead.Priority,
            Score: lead.Score,
            ScoreVersion: lead.ScoreVersion,
            ScoreUpdatedAt: lead.ScoreUpdatedAt,
            DiscardReason: lead.DiscardReason,
            OwnerUserId: lead.OwnerUserId,
            QualifiedAt: lead.QualifiedAt,
            QualifiedByUserId: lead.QualifiedByUserId,
            ConvertedCompanyId: lead.ConvertedCompanyId,
            ConvertedContactId: lead.ConvertedContactId,
            ConvertedOpportunityId: lead.ConvertedOpportunityId,
            CreatedAt: lead.CreatedAt,
            UpdatedAt: lead.UpdatedAt,
            ClientIp: includeSensitive ? lead.ClientIp : null,
            ClientUserAgent: includeSensitive ? lead.ClientUserAgent : null,
            RowVersion: lead.RowVersion);
    }

    private Task RecordLeadEventAsync(Lead lead, string type, string title, string? summary, string stage, CancellationToken ct)
    {
        return _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Lead,
            lead.Id,
            type,
            title,
            Summary: summary,
            LeadId: lead.Id,
            CompanyId: lead.ConvertedCompanyId,
            ContactId: lead.ConvertedContactId,
            OpportunityId: lead.ConvertedOpportunityId,
            Metadata: new Dictionary<string, string?>
            {
                ["status"] = lead.Status.ToString(),
                ["priority"] = lead.Priority.ToString()
            },
            SourceEventId: $"lead-{stage}:{lead.Id}"), ct);
    }

}
