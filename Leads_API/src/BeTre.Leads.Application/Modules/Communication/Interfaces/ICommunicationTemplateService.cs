using BeTre.Leads.Application.Modules.Communication.Dtos;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public interface ICommunicationTemplateService
{
    Task<IReadOnlyCollection<CommunicationTemplateDto>> ListAsync(bool? onlyActive, CancellationToken ct);

    Task<CommunicationTemplateDto?> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyCollection<CommunicationTemplateRevisionDto>> RevisionsAsync(
        Guid id,
        CancellationToken ct);

    Task<CommunicationTemplateDto> CreateAsync(
        CommunicationTemplateCreateRequest request,
        CancellationToken ct);

    Task<CommunicationTemplateDto?> UpdateAsync(
        Guid id,
        CommunicationTemplateUpdateRequest request,
        CancellationToken ct);

    Task<CommunicationTemplateDto?> AddRevisionAsync(
        Guid id,
        CommunicationTemplateRevisionRequest request,
        CancellationToken ct);

    Task<CommunicationTemplateDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<CommunicationTemplateDto?> DeactivateAsync(Guid id, CancellationToken ct);

    Task<CommunicationTemplatePreviewDto?> PreviewAsync(
        Guid id,
        CommunicationTemplatePreviewRequest request,
        CancellationToken ct);
}
