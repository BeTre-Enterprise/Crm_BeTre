using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication.Templates;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Application.Modules.Communication;

public sealed class CommunicationTemplateService : ICommunicationTemplateService
{
    private readonly ICommunicationTemplateRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly Func<Guid?> _currentUserId;

    public CommunicationTemplateService(
        ICommunicationTemplateRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        Func<Guid?> currentUserId)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _currentUserId = currentUserId;
    }

    public async Task<IReadOnlyCollection<CommunicationTemplateDto>> ListAsync(
        bool? onlyActive,
        CancellationToken ct) =>
        (await _repo.ListAsync(onlyActive, ct)).Select(ToDto).ToList();

    public async Task<CommunicationTemplateDto?> GetAsync(Guid id, CancellationToken ct) =>
        await _repo.FindAsync(id, ct) is { } template ? ToDto(template) : null;

    public async Task<IReadOnlyCollection<CommunicationTemplateRevisionDto>> RevisionsAsync(
        Guid id,
        CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return Array.Empty<CommunicationTemplateRevisionDto>();

        return template.Revisions
            .OrderByDescending(revision => revision.Number)
            .Select(ToDto)
            .ToList();
    }

    public async Task<CommunicationTemplateDto> CreateAsync(
        CommunicationTemplateCreateRequest request,
        CancellationToken ct)
    {
        if (await _repo.CodeExistsAsync(request.Code.Trim(), ct))
            throw new DomainException($"Ja existe um template com o codigo '{request.Code.Trim()}'.");

        var actor = _currentUserId();
        var template = CommunicationTemplate.Create(
            request.Code,
            request.Name,
            request.Category,
            request.Channel,
            request.Purpose,
            request.Subject,
            request.Body,
            request.Variables ?? Array.Empty<string>(),
            actor);

        await _repo.AddAsync(template, ct);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(template, "created", ct);

        return ToDto(template);
    }

    public async Task<CommunicationTemplateDto?> UpdateAsync(
        Guid id,
        CommunicationTemplateUpdateRequest request,
        CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return null;

        template.UpdateIdentity(
            request.Name,
            request.Category,
            request.Channel,
            request.Purpose,
            _currentUserId());

        await _uow.CommitAsync(ct);
        await WriteAuditAsync(template, "updated", ct);

        return ToDto(template);
    }

    public async Task<CommunicationTemplateDto?> AddRevisionAsync(
        Guid id,
        CommunicationTemplateRevisionRequest request,
        CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return null;

        var revision = template.AddRevision(
            request.Subject,
            request.Body,
            request.Variables ?? Array.Empty<string>(),
            _currentUserId());

        await _repo.AddRevisionAsync(revision, ct);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(template, "revised", ct);

        return ToDto(template);
    }

    public async Task<CommunicationTemplateDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return null;

        template.Activate(_currentUserId());
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(template, "activated", ct);

        return ToDto(template);
    }

    public async Task<CommunicationTemplateDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return null;

        template.Deactivate(_currentUserId());
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(template, "deactivated", ct);

        return ToDto(template);
    }

    public async Task<CommunicationTemplatePreviewDto?> PreviewAsync(
        Guid id,
        CommunicationTemplatePreviewRequest request,
        CancellationToken ct)
    {
        var template = await _repo.FindAsync(id, ct);
        if (template is null) return null;

        var revision = template.CurrentRevision();
        var values = request.Values ?? new Dictionary<string, string>();
        var result = TemplateRenderer.Render(revision, values);

        return new CommunicationTemplatePreviewDto(
            Rendered: result.Succeeded,
            Subject: result.Subject,
            Body: result.Body,
            HtmlBody: result.Succeeded ? TemplateRenderer.ToSafeHtml(result.Body!) : null,
            Failure: result.Failure,
            Offending: result.Offending,
            Variables: revision.Variables());
    }

    private Task WriteAuditAsync(CommunicationTemplate template, string change, CancellationToken ct) =>
        _audit.WriteAsync(
            new AuditWriteRequest(
                Action: AuditActions.CommunicationTemplateChanged,
                EntityType: "CommunicationTemplate",
                EntityId: template.Id.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    change,
                    code = template.Code,
                    channel = template.Channel.ToString(),
                    purpose = template.Purpose.ToString(),
                    isActive = template.IsActive,

                    revision = template.CurrentRevisionNumber,
                })),
            ct);

    private static CommunicationTemplateDto ToDto(CommunicationTemplate template) =>
        new(
            template.Id,
            template.Code,
            template.Name,
            template.Category,
            template.Channel,
            template.Purpose,
            template.IsActive,
            template.CurrentRevisionNumber,
            template.Revisions
                .Where(revision => revision.Number == template.CurrentRevisionNumber)
                .Select(ToDto)
                .FirstOrDefault(),
            template.CreatedAt,
            template.UpdatedAt);

    private static CommunicationTemplateRevisionDto ToDto(CommunicationTemplateRevision revision) =>
        new(
            revision.Id,
            revision.Number,
            revision.Subject,
            revision.Body,
            revision.Variables(),
            revision.CreatedAt);
}
