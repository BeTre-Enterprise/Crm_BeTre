using BeTre.Leads.Domain.Communication.Templates;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public interface ICommunicationTemplateRepository
{
    Task<IReadOnlyList<CommunicationTemplate>> ListAsync(bool? onlyActive, CancellationToken ct);

    Task<CommunicationTemplate?> FindAsync(Guid id, CancellationToken ct);

    Task<CommunicationTemplate?> FindByCodeAsync(string code, CancellationToken ct);

    Task<bool> CodeExistsAsync(string code, CancellationToken ct);

    Task AddAsync(CommunicationTemplate template, CancellationToken ct);

    Task AddRevisionAsync(CommunicationTemplateRevision revision, CancellationToken ct);
}
