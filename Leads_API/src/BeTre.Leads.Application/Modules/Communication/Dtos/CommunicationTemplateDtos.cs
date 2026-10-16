using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Templates;

namespace BeTre.Leads.Application.Modules.Communication.Dtos;

public sealed record CommunicationTemplateDto(
    Guid Id,
    string Code,
    string Name,
    CommunicationTemplateCategory Category,
    CommunicationChannel Channel,
    CommunicationPurpose Purpose,
    bool IsActive,
    int CurrentRevisionNumber,
    CommunicationTemplateRevisionDto? CurrentRevision,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CommunicationTemplateRevisionDto(
    Guid Id,
    int Number,
    string? Subject,
    string Body,
    IReadOnlyList<string> Variables,
    DateTime CreatedAt);

public sealed record CommunicationTemplateCreateRequest(
    string Code,
    string Name,
    CommunicationTemplateCategory Category,
    CommunicationChannel Channel,
    CommunicationPurpose Purpose,
    string? Subject,
    string Body,
    IReadOnlyList<string> Variables);

public sealed record CommunicationTemplateUpdateRequest(
    string Name,
    CommunicationTemplateCategory Category,
    CommunicationChannel Channel,
    CommunicationPurpose Purpose);

public sealed record CommunicationTemplateRevisionRequest(
    string? Subject,
    string Body,
    IReadOnlyList<string> Variables);

public sealed record CommunicationTemplatePreviewRequest(
    IReadOnlyDictionary<string, string>? Values);

public sealed record CommunicationTemplatePreviewDto(
    bool Rendered,
    string? Subject,
    string? Body,
    string? HtmlBody,
    TemplateRenderFailure Failure,
    IReadOnlyList<string> Offending,
    IReadOnlyList<string> Variables);
