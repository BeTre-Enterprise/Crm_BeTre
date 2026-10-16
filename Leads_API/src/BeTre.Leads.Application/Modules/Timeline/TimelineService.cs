using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;
using System.Text.Json;

namespace BeTre.Leads.Application.Modules.Timeline;

public sealed class TimelineService : ITimelineService
{
    private const int MaxPageSize = 100;

    private readonly ITimelineRepository _repo;
    private readonly IUnitOfWork _uow;

    public TimelineService(ITimelineRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public Task<PagedResult<TimelineItem>> SearchAsync(TimelineQueryRequest request, CancellationToken ct)
    {
        if (!TimelineEntityTypes.TryNormalize(request.entityType, out var entityType))
            throw new ValidationException($"EntityType deve ser um dos valores suportados: {string.Join(", ", TimelineEntityTypes.Supported)}.");

        if (request.entityId == Guid.Empty)
            throw new ValidationException("EntityId e obrigatorio.");

        var eventType = TrimToNull(request.eventType);
        if (eventType is not null && !TimelineEventTypes.IsSupported(eventType))
            throw new ValidationException($"Tipo de evento fora do catalogo: {eventType}.");

        var channel = TimelineChannels.Normalize(request.channel);
        if (channel is "")
            throw new ValidationException($"Canal invalido: {request.channel}.");

        if (request.from is not null && request.to is not null && request.from > request.to)
            throw new ValidationException("O inicio do periodo precisa vir antes do fim.");

        var page = request.page < 1 ? 1 : request.page;
        var pageSize = request.pageSize switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => request.pageSize
        };

        return _repo.SearchAsync(request with
        {
            entityType = entityType,
            page = page,
            pageSize = pageSize,
            eventType = eventType,
            channel = channel
        }, ct);
    }

    public async Task<TimelineItem> AppendAsync(TimelineAppendRequest request, CancellationToken ct)
    {
        if (request.SourceEventId is { Length: > 0 })
        {
            var existing = await _repo.FindBySourceEventIdAsync(request.SourceEventId, ct);
            if (existing is not null)
            {

                return await _repo.GetItemAsync(existing.Id, ct)
                    ?? throw new InvalidOperationException("Evento existente nao encontrado.");
            }
        }

        var timelineEvent = TimelineEvent.Create(
            request.SubjectType,
            request.SubjectId,
            request.Type,
            request.Title,
            request.Summary,
            request.OccurredAt,
            request.ActorUserId,
            request.Channel,
            request.LeadId,
            request.CompanyId,
            request.ContactId,
            request.OpportunityId,
            request.AttachmentId,
            request.Metadata is null ? null : JsonSerializer.Serialize(request.Metadata),
            request.IsSensitive,
            request.SourceEventId);

        await _repo.AddAsync(timelineEvent, ct);
        await _uow.CommitAsync(ct);

        return await _repo.GetItemAsync(timelineEvent.Id, ct)
            ?? throw new InvalidOperationException("Evento criado nao encontrado.");
    }

    public async Task<OpportunityTimelineEventDto> CreateOpportunityEventAsync(
        Guid opportunityId,
        Guid actorUserId,
        OpportunityTimelineEventCreateRequest request,
        CancellationToken ct)
    {
        if (opportunityId == Guid.Empty || !await _repo.OpportunityExistsAsync(opportunityId, ct))
            throw new ValidationException("Oportunidade nao encontrada.");
        if (actorUserId == Guid.Empty || !await _repo.UserExistsAsync(actorUserId, ct))
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        var type = NormalizeEventType(request.type);
        var channel = NormalizeChannel(request.channel);
        if (request.attachmentId is Guid attachmentId &&
            !await _repo.AttachmentExistsForOpportunityAsync(attachmentId, opportunityId, ct))
            throw new ValidationException("Anexo vinculado nao encontrado para a oportunidade.");

        var (companyId, contactId) = await _repo.GetOpportunityContextAsync(opportunityId, ct);

        var item = await AppendAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Opportunity,
            opportunityId,
            type,
            request.title,
            request.description,
            request.occurredAt,
            actorUserId,
            channel,
            CompanyId: companyId,
            ContactId: contactId,
            OpportunityId: opportunityId,
            AttachmentId: request.attachmentId,
            Metadata: request.metadata), ct);

        return new OpportunityTimelineEventDto(
            item.id,
            opportunityId,
            item.eventType,
            item.title,
            item.description,
            item.occurredAt,
            actorUserId,
            item.actorName,
            item.actorEmail,
            item.channel,
            item.attachmentId,
            item.metadata,
            item.occurredAt);
    }

    public static string NormalizeEventType(string value)
    {
        var normalized = TimelineEventTypes.NormalizeManual(value);
        if (normalized.Length == 0)
            throw new ValidationException("Tipo de evento invalido.");

        return normalized;
    }

    public static string? NormalizeChannel(string? value)
    {
        var normalized = TimelineChannels.Normalize(value);
        if (normalized is "")
            throw new ValidationException("Canal do evento invalido.");

        return normalized;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
