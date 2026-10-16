using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Domain.Shared.Exceptions;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.CommercialAgreements;

public sealed class CommercialAgreementService : ICommercialAgreementService
{
    private readonly ICommercialAgreementRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;

    public CommercialAgreementService(
        ICommercialAgreementRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
    }

    public Task<CommercialAgreementDto?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _repo.GetDetailsByIdAsync(id, ct);

    public Task<CommercialAgreementDto?> GetByOpportunityAsync(Guid opportunityId, CancellationToken ct) =>
        _repo.GetByOpportunityAsync(opportunityId, ct);

    public async Task<CommercialAgreementDto?> AttachLegalDocumentAsync(
        Guid id,
        CommercialAgreementLegalDocumentRequest request,
        CancellationToken ct)
    {
        var agreement = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (agreement is null)
            return null;

        if (request is null || request.attachmentId == Guid.Empty)
            throw new ValidationException("attachmentId é obrigatório.");

        if (!await _repo.AttachmentBelongsToAgreementAsync(request.attachmentId, agreement, ct))
        {
            throw new ValidationException(
                "Anexo não encontrado neste negócio. Envie o contrato como anexo da "
                + "oportunidade ou da proposta antes de vinculá-lo ao acordo.");
        }

        var oldValues = JsonSerializer.Serialize(new
        {
            agreement.LegalDocumentAttachmentId,
            agreement.LegalDocumentAttachedAt
        });

        agreement.AttachLegalDocument(request.attachmentId, DateTime.UtcNow);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.CommercialAgreementAttachDocument,
            EntityType: "CommercialAgreement",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(new
            {
                agreement.LegalDocumentAttachmentId,
                agreement.LegalDocumentAttachedAt
            })), ct);

        return await _repo.GetDetailsByIdAsync(id, ct);
    }
}
