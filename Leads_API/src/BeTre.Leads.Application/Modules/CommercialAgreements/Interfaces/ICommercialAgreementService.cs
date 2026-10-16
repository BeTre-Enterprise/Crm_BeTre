using BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;

namespace BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;

public interface ICommercialAgreementService
{
    Task<CommercialAgreementDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CommercialAgreementDto?> GetByOpportunityAsync(Guid opportunityId, CancellationToken ct);

    Task<CommercialAgreementDto?> AttachLegalDocumentAsync(
        Guid id,
        CommercialAgreementLegalDocumentRequest request,
        CancellationToken ct);
}
