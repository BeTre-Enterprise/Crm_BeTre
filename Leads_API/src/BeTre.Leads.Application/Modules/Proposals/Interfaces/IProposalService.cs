using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Proposals.Dtos;

namespace BeTre.Leads.Application.Modules.Proposals.Interfaces;

public interface IProposalService
{
    Task<PagedResult<ProposalDto>> SearchAsync(ProposalListRequest request, CancellationToken ct);
    Task<ProposalDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct, bool includeRemoved = false);
    Task<string?> GenerateHtmlAsync(Guid id, CancellationToken ct);
    Task<ProposalPdfDocumentDto?> GeneratePdfAsync(Guid id, Guid actorUserId, CancellationToken ct);
    Task<ProposalDetailsDto> CreateAsync(Guid opportunityId, ProposalUpsertRequest request, CancellationToken ct);
    Task<ProposalDetailsDto?> CreateFromEstimateAsync(ProposalFromEstimateRequest request, CancellationToken ct);
    Task<ProposalDetailsDto?> UpdateAsync(Guid id, ProposalUpsertRequest request, CancellationToken ct);
    Task<ProposalDetailsDto?> SendAsync(Guid id, ProposalSendRequest request, Guid? actorUserId, CancellationToken ct);
    Task<ProposalDetailsDto?> CreateRevisionAsync(Guid id, ProposalRevisionRequest request, CancellationToken ct);
    Task<IReadOnlyList<ProposalVersionSummaryDto>> GetVersionsAsync(Guid opportunityId, CancellationToken ct);
    Task<ProposalDetailsDto?> AcceptAsync(Guid id, CancellationToken ct);
    Task<ProposalDetailsDto?> RejectAsync(Guid id, ProposalRejectRequest request, CancellationToken ct);
    Task<ProposalDetailsDto?> CancelAsync(Guid id, ProposalCancelRequest request, CancellationToken ct);

    Task<ProposalDetailsDto?> RemoveAsync(Guid id, string? reason, CancellationToken ct);
    Task<ProposalDetailsDto?> RestoreAsync(Guid id, CancellationToken ct);

    Task<ProposalHardDeleteRefusalDto?> HardDeleteAsync(Guid id, string? reason, CancellationToken ct);
}
