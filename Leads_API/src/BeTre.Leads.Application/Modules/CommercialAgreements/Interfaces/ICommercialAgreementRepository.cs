using BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;
using BeTre.Leads.Domain.CommercialAgreements;

namespace BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;

public interface ICommercialAgreementRepository
{
    Task AddAsync(CommercialAgreement agreement, CancellationToken ct);

    Task<bool> ExistsForProposalAsync(Guid proposalId, CancellationToken ct);

    Task<CommercialAgreement?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<CommercialAgreementDto?> GetDetailsByIdAsync(Guid id, CancellationToken ct);

    Task<CommercialAgreementDto?> GetByOpportunityAsync(Guid opportunityId, CancellationToken ct);

    Task<(Guid CompanyId, string CompanyName, Guid? OwnerUserId, string? OwnerName)?> GetClosingContextAsync(
        Guid opportunityId,
        CancellationToken ct);

    Task<IReadOnlyList<CommercialAgreementParty>> GetPartiesAsync(Guid opportunityId, CancellationToken ct);

    Task<Guid> GetProposalIdentityAsync(Guid opportunityId, Guid proposalId, CancellationToken ct);

    Task<bool> AttachmentBelongsToAgreementAsync(Guid attachmentId, CommercialAgreement agreement, CancellationToken ct);
}
