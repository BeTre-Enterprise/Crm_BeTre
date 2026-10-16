using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Deduplication.Interfaces;

public interface IDeduplicationRepository
{
    Task<Lead?> GetLeadAsync(Guid id, bool tracking, CancellationToken ct);
    Task<Company?> GetCompanyAsync(Guid id, bool tracking, CancellationToken ct);
    Task<Contact?> GetContactAsync(Guid id, bool tracking, CancellationToken ct);
    Task<IReadOnlyCollection<DuplicateCandidateDto>> FindLeadDuplicatesAsync(LeadIdentity identity, CancellationToken ct);
    Task<IReadOnlyCollection<DuplicateCandidateDto>> FindCompanyDuplicatesAsync(CompanyIdentity identity, CancellationToken ct);
    Task<IReadOnlyCollection<DuplicateCandidateDto>> FindContactDuplicatesAsync(ContactIdentity identity, CancellationToken ct);

    Task<IReadOnlyDictionary<string, int>> CountLeadRelationshipsAsync(Guid loserId, CancellationToken ct);

    Task<IReadOnlyDictionary<string, int>> CountCompanyRelationshipsAsync(Guid loserId, CancellationToken ct);

    Task<IReadOnlyDictionary<string, int>> CountContactRelationshipsAsync(Guid loserId, CancellationToken ct);

    Task<IReadOnlyDictionary<string, int>> ReassignLeadRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct);
    Task<IReadOnlyDictionary<string, int>> ReassignCompanyRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct);
    Task<IReadOnlyDictionary<string, int>> ReassignContactRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct);
}
