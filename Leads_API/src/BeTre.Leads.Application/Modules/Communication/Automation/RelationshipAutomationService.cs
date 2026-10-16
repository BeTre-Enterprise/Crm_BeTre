using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Automation;
using BeTre.Leads.Domain.Communication.Templates;
using BeTre.Leads.Domain.ImportantDates;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Timeline;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Application.Modules.Communication.Automation;

public sealed class RelationshipAutomationService : IRelationshipAutomationService
{
    private readonly IAutomationRepository _repo;
    private readonly ICommunicationTemplateRepository _templates;
    private readonly ICommunicationPreferenceRepository _preferences;
    private readonly IEmailDeliveryChannel _email;
    private readonly ITimelineWriter _timeline;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ILogger<RelationshipAutomationService> _logger;
    private readonly Func<Guid?> _currentUserId;

    public RelationshipAutomationService(
        IAutomationRepository repo,
        ICommunicationTemplateRepository templates,
        ICommunicationPreferenceRepository preferences,
        IEmailDeliveryChannel email,
        ITimelineWriter timeline,
        IUnitOfWork uow,
        IAuditWriter audit,
        ILogger<RelationshipAutomationService> logger,
        Func<Guid?> currentUserId)
    {
        _repo = repo;
        _templates = templates;
        _preferences = preferences;
        _email = email;
        _timeline = timeline;
        _uow = uow;
        _audit = audit;
        _logger = logger;
        _currentUserId = currentUserId;
    }

    public async Task<IReadOnlyCollection<AutomationRuleDto>> ListRulesAsync(
        bool? onlyActive,
        CancellationToken ct)
    {
        var rules = await _repo.ListRulesAsync(onlyActive, ct);
        var result = new List<AutomationRuleDto>(rules.Count);

        foreach (var rule in rules)
            result.Add(await ToDtoAsync(rule, ct));

        return result;
    }

    public async Task<AutomationRuleDto?> GetRuleAsync(Guid id, CancellationToken ct) =>
        await _repo.FindRuleAsync(id, ct) is { } rule ? await ToDtoAsync(rule, ct) : null;

    public async Task<AutomationRuleDto> CreateRuleAsync(
        AutomationRuleUpsertRequest request,
        CancellationToken ct)
    {
        await EnsureTemplateFitsAsync(request, ct);

        var rule = AutomationRule.Create(
            request.Name,
            request.Type,
            request.TemplateId,
            request.SendHourLocal,
            _currentUserId());

        await _repo.AddRuleAsync(rule, ct);
        await _uow.CommitAsync(ct);
        await AuditAsync(rule, "created", ct);

        return await ToDtoAsync(rule, ct);
    }

    public async Task<AutomationRuleDto?> UpdateRuleAsync(
        Guid id,
        AutomationRuleUpsertRequest request,
        CancellationToken ct)
    {
        var rule = await _repo.FindRuleAsync(id, ct);
        if (rule is null) return null;

        await EnsureTemplateFitsAsync(request, ct);

        rule.Update(request.Name, request.Type, request.TemplateId, request.SendHourLocal, _currentUserId());
        await _uow.CommitAsync(ct);
        await AuditAsync(rule, "updated", ct);

        return await ToDtoAsync(rule, ct);
    }

    public async Task<AutomationRuleDto?> ActivateRuleAsync(Guid id, CancellationToken ct)
    {
        var rule = await _repo.FindRuleAsync(id, ct);
        if (rule is null) return null;

        var template = await _templates.FindAsync(rule.TemplateId, ct)
            ?? throw new DomainException("A regra aponta para um template que não existe.");

        if (!template.IsActive)
            throw new DomainException("Ative o template antes de ligar a regra.");

        EnsureRenderable(template);

        rule.Activate(_currentUserId());
        await _uow.CommitAsync(ct);
        await AuditAsync(rule, "activated", ct);

        return await ToDtoAsync(rule, ct);
    }

    public async Task<AutomationRuleDto?> DeactivateRuleAsync(Guid id, CancellationToken ct)
    {
        var rule = await _repo.FindRuleAsync(id, ct);
        if (rule is null) return null;

        rule.Deactivate(_currentUserId());
        await _uow.CommitAsync(ct);
        await AuditAsync(rule, "deactivated", ct);

        return await ToDtoAsync(rule, ct);
    }

    public async Task<IReadOnlyCollection<CommunicationDeliveryDto>> ListDeliveriesAsync(
        Guid? ruleId,
        DeliveryStatus? status,
        int take,
        CancellationToken ct)
    {
        var deliveries = await _repo.ListDeliveriesAsync(ruleId, status, Math.Clamp(take, 1, 200), ct);
        var names = await _repo.RuleNamesAsync(
            deliveries.Select(delivery => delivery.RuleId).Distinct().ToArray(),
            ct);

        return deliveries.Select(delivery => ToDto(delivery, names)).ToList();
    }

    public async Task<AutomationRunSummaryDto> RunAsync(
        DateOnly day,
        TimeOnly localTime,
        CancellationToken ct)
    {
        var rules = (await _repo.ListRulesAsync(onlyActive: true, ct))
            .Where(rule => rule.IsDueAt(localTime))
            .ToArray();

        var processed = 0;
        var sent = 0;
        var skipped = 0;
        var failed = 0;
        var alreadyHandled = 0;
        var withoutRecipient = 0;

        foreach (var rule in rules)
        {
            var template = await _templates.FindAsync(rule.TemplateId, ct);

            var candidates = (await _repo.FindCandidatesAsync(rule.TargetDateType, day.Month, ct))
                .Where(target => PartialDate.Create(target.Day, target.Month, target.Year).OccursOn(day))
                .ToArray();

            if (candidates.Length == 0) continue;

            var channel = template?.Channel ?? CommunicationChannel.Email;

            var keys = candidates
                .Where(target => target.ContactId is not null)
                .ToDictionary(
                    target => target,
                    target => DeliveryIdempotency.KeyFor(
                        rule.Id, target.ContactId!.Value, day.Year, channel));

            var existing = await _repo.ExistingKeysAsync(keys.Values.Distinct().ToArray(), ct);

            foreach (var target in candidates)
            {

                if (target.ContactId is null)
                {
                    withoutRecipient++;
                    continue;
                }

                var key = keys[target];

                if (existing.Contains(key))
                {
                    alreadyHandled++;
                    continue;
                }

                processed++;
                var outcome = await HandleAsync(rule, template, target, key, channel, day, ct);

                switch (outcome)
                {
                    case DeliveryStatus.Sent: sent++; break;
                    case DeliveryStatus.Skipped: skipped++; break;
                    case DeliveryStatus.Failed: failed++; break;
                    default: break;
                }
            }
        }

        _logger.LogInformation(
            "Automação de relacionamento {Day}: {Rules} regra(s), {Processed} processado(s), "
            + "{Sent} enviado(s), {Skipped} pulado(s), {Failed} falha(s), {Already} já tratado(s), "
            + "{WithoutRecipient} sem destinatário.",
            day,
            rules.Length,
            processed,
            sent,
            skipped,
            failed,
            alreadyHandled,
            withoutRecipient);

        return new AutomationRunSummaryDto(
            day, rules.Length, processed, sent, skipped, failed, alreadyHandled, withoutRecipient);
    }

    private async Task<DeliveryStatus> HandleAsync(
        AutomationRule rule,
        CommunicationTemplate? template,
        AutomationTarget target,
        string key,
        CommunicationChannel channel,
        DateOnly day,
        CancellationToken ct)
    {
        var revisionNumber = template?.CurrentRevisionNumber ?? 0;
        var purpose = template?.Purpose ?? CommunicationPurpose.CommercialRelationship;

        var delivery = CommunicationDelivery.Schedule(
            rule.Id,
            rule.TemplateId,
            revisionNumber,
            target.ContactId!.Value,
            target.CompanyId,
            channel,
            purpose,
            key,
            day);

        await _repo.AddDeliveryAsync(delivery, ct);

        var skip = await ResolveSkipAsync(template, target, channel, purpose, ct);
        if (skip is not null)
        {
            delivery.MarkSkipped(skip.Value);
            await _uow.CommitAsync(ct);
            return DeliveryStatus.Skipped;
        }

        var revision = template!.CurrentRevision();
        var render = TemplateRenderer.Render(revision, ValuesFor(revision, target));

        if (!render.Succeeded)
        {
            delivery.MarkSkipped(DeliverySkipReason.RenderFailed);
            await _uow.CommitAsync(ct);
            return DeliveryStatus.Skipped;
        }

        try
        {
            await _email.DeliverAsync(
                new EmailMessage
                {
                    To = [new EmailRecipient(target.Email!, target.ContactName)],
                    Subject = render.Subject ?? template.Name,
                    TextBody = render.Body,
                    HtmlBody = TemplateRenderer.ToSafeHtml(render.Body!),
                    Purpose = purpose,
                    CorrelationId = $"delivery:{delivery.Id}",
                    IdempotencyKey = key,
                },
                ct);

            delivery.MarkSent();
            await RecordTimelineAsync(delivery, template, target.CompanyId, sent: true, ct);
            await _uow.CommitAsync(ct);
            return DeliveryStatus.Sent;
        }
        catch (EmailDeliveryException ex)
        {
            var kind = Translate(ex.Failure);
            delivery.MarkFailed(kind);

            if (kind != DeliveryFailureKind.Transient)
                await RecordTimelineAsync(delivery, template, target.CompanyId, sent: false, ct);

            await _uow.CommitAsync(ct);

            _logger.LogWarning(
                "Entrega {DeliveryId} falhou ({Kind}).",
                delivery.Id,
                ex.Failure);

            return DeliveryStatus.Failed;
        }
    }

    private async Task<DeliverySkipReason?> ResolveSkipAsync(
        CommunicationTemplate? template,
        AutomationTarget target,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        CancellationToken ct)
    {
        if (template is null || !template.IsActive)
            return DeliverySkipReason.TemplateInactive;

        var channelPreference = await _preferences.FindAsync(target.ContactId!.Value, channel, null, ct);
        var purposePreference = await _preferences.FindAsync(target.ContactId!.Value, channel, purpose, ct);

        var decision = CommunicationGate.CanSend(
            channelPreference?.State,
            purposePreference?.State ?? CommunicationState.Unknown,
            purpose);

        if (!decision.Allowed) return DeliverySkipReason.NotAllowed;

        var address = channel == CommunicationChannel.Email ? target.Email : target.WhatsApp;
        if (string.IsNullOrWhiteSpace(address)) return DeliverySkipReason.NoAddress;

        return null;
    }

    private static Dictionary<string, string> ValuesFor(
        CommunicationTemplateRevision revision,
        AutomationTarget target)
    {
        var available = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [AutomationVariables.ContactName] = target.ContactName,
            [AutomationVariables.ContactFirstName] = AutomationVariables.FirstNameOf(target.ContactName),
            [AutomationVariables.CompanyName] = target.CompanyName ?? string.Empty,
        };

        return revision.Variables()
            .Where(available.ContainsKey)
            .ToDictionary(name => name, name => available[name], StringComparer.Ordinal);
    }

    public async Task<CommunicationDeliveryDto?> RetryAsync(Guid deliveryId, CancellationToken ct)
    {
        var delivery = await _repo.FindDeliveryAsync(deliveryId, ct);
        if (delivery is null) return null;

        if (!delivery.CanRetry)
            throw new DomainException("Este envio não pode ser tentado de novo.");

        var template = await _templates.FindAsync(delivery.TemplateId, ct);
        if (template is null || !template.IsActive)
            throw new DomainException("O template saiu de circulação.");

        var channelPreference = await _preferences.FindAsync(delivery.ContactId, delivery.Channel, null, ct);
        var purposePreference = await _preferences.FindAsync(
            delivery.ContactId, delivery.Channel, delivery.Purpose, ct);

        var decision = CommunicationGate.CanSend(
            channelPreference?.State,
            purposePreference?.State ?? CommunicationState.Unknown,
            delivery.Purpose);

        if (!decision.Allowed)
            throw new DomainException("A preferência do contato mudou e não permite mais este envio.");

        var recipient = await _repo.FindRecipientAsync(delivery.ContactId, ct)
            ?? throw new DomainException("O contato deste envio não está mais disponível.");

        var address = delivery.Channel == CommunicationChannel.Email ? recipient.Email : recipient.WhatsApp;
        if (string.IsNullOrWhiteSpace(address))
            throw new DomainException("O contato não tem endereço para este canal.");

        var revision = template.CurrentRevision();
        var render = TemplateRenderer.Render(revision, ValuesFor(revision, recipient));

        if (!render.Succeeded)
            throw new DomainException("O template não renderiza com os dados deste contato.");

        try
        {
            await _email.DeliverAsync(
                new EmailMessage
                {
                    To = [new EmailRecipient(address!, recipient.ContactName)],
                    Subject = render.Subject ?? template.Name,
                    TextBody = render.Body,
                    HtmlBody = TemplateRenderer.ToSafeHtml(render.Body!),
                    Purpose = delivery.Purpose,
                    CorrelationId = $"delivery:{delivery.Id}",
                    IdempotencyKey = delivery.IdempotencyKey,
                },
                ct);

            delivery.MarkSent();

            await RecordTimelineAsync(delivery, template, delivery.CompanyId, sent: true, ct);
        }
        catch (EmailDeliveryException ex)
        {
            var kind = Translate(ex.Failure);
            delivery.MarkFailed(kind);

            if (kind != DeliveryFailureKind.Transient)
                await RecordTimelineAsync(delivery, template, delivery.CompanyId, sent: false, ct);

            _logger.LogWarning("Retry da entrega {DeliveryId} falhou ({Kind}).", delivery.Id, ex.Failure);
        }

        await _uow.CommitAsync(ct);

        var names = await _repo.RuleNamesAsync([delivery.RuleId], ct);
        return ToDto(delivery, names);
    }

    private async Task EnsureTemplateFitsAsync(AutomationRuleUpsertRequest request, CancellationToken ct)
    {
        var template = await _templates.FindAsync(request.TemplateId, ct)
            ?? throw new DomainException("Template não encontrado.");

        if (template.Purpose != CommunicationPurpose.CommercialRelationship)
            throw new DomainException(
                "Automação de relacionamento exige template com finalidade de relacionamento comercial.");
    }

    private static void EnsureRenderable(CommunicationTemplate template)
    {
        var revision = template.CurrentRevision();
        var unknown = revision.Variables()
            .Where(name => !AutomationVariables.All.Contains(name, StringComparer.Ordinal))
            .ToArray();

        if (unknown.Length > 0)
            throw new DomainException(
                "O template usa variáveis que a automação não sabe preencher: "
                + string.Join(", ", unknown)
                + ".");
    }

    private static DeliveryFailureKind Translate(EmailDeliveryFailure failure) => failure switch
    {
        EmailDeliveryFailure.Transient => DeliveryFailureKind.Transient,
        EmailDeliveryFailure.Configuration => DeliveryFailureKind.Configuration,
        _ => DeliveryFailureKind.Permanent,
    };

    private async Task<AutomationRuleDto> ToDtoAsync(AutomationRule rule, CancellationToken ct)
    {
        var template = await _templates.FindAsync(rule.TemplateId, ct);

        return new AutomationRuleDto(
            rule.Id,
            rule.Name,
            rule.Type,
            rule.TemplateId,
            template?.Name,
            template?.Code,
            template?.IsActive ?? false,
            template?.Channel ?? CommunicationChannel.Email,
            template?.Purpose ?? CommunicationPurpose.CommercialRelationship,
            rule.IsActive,
            rule.SendHourLocal,
            rule.CreatedAt,
            rule.UpdatedAt);
    }

    private static CommunicationDeliveryDto ToDto(
        CommunicationDelivery delivery,
        IReadOnlyDictionary<Guid, string> ruleNames) =>
        new(
            delivery.Id,
            delivery.RuleId,
            ruleNames.TryGetValue(delivery.RuleId, out var name) ? name : null,
            delivery.TemplateId,
            delivery.TemplateRevisionNumber,
            delivery.ContactId,
            delivery.CompanyId,
            delivery.Channel,
            delivery.Purpose,
            delivery.Status,
            delivery.SkipReason,
            delivery.FailureKind,
            delivery.Attempts,
            delivery.ScheduledFor,
            delivery.OccurrenceYear,
            delivery.CreatedAt,
            delivery.SentAt,
            delivery.CanRetry);

    private Task RecordTimelineAsync(
        CommunicationDelivery delivery,
        CommunicationTemplate? template,
        Guid? companyId,
        bool sent,
        CancellationToken ct)
    {
        var channelLabel = delivery.Channel == CommunicationChannel.Email ? "E-mail" : "WhatsApp";

        return _timeline.RecordAsync(
            new TimelineAppendRequest(
                TimelineEntityTypes.Contact,
                delivery.ContactId,
                sent ? TimelineEventTypes.CommunicationSent : TimelineEventTypes.CommunicationFailed,
                sent
                    ? $"{channelLabel} de relacionamento enviado"
                    : $"{channelLabel} de relacionamento não entregue",
                Summary: template?.Name,
                OccurredAt: delivery.SentAt ?? DateTime.UtcNow,
                Channel: delivery.Channel == CommunicationChannel.Email
                    ? TimelineChannels.Email
                    : TimelineChannels.WhatsApp,
                CompanyId: companyId,
                ContactId: delivery.ContactId,
                Metadata: new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    ["channel"] = delivery.Channel.ToString(),
                    ["purpose"] = delivery.Purpose.ToString(),
                    ["templateCode"] = template?.Code,
                    ["templateRevision"] = delivery.TemplateRevisionNumber.ToString(),
                    ["status"] = delivery.Status.ToString(),
                    ["source"] = "automation",

                    ["deliveryId"] = delivery.Id.ToString(),
                },
                SourceEventId: $"communication-delivery:{delivery.Id}"),
            ct);
    }

    private Task AuditAsync(AutomationRule rule, string change, CancellationToken ct) =>
        _audit.WriteAsync(
            new AuditWriteRequest(
                Action: AuditActions.CommunicationAutomationChanged,
                EntityType: "AutomationRule",
                EntityId: rule.Id.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    change,
                    name = rule.Name,
                    type = rule.Type.ToString(),
                    templateId = rule.TemplateId,
                    isActive = rule.IsActive,
                    sendHourLocal = rule.SendHourLocal,
                })),
            ct);
}
