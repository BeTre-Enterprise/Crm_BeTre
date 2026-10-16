using BeTre.Leads.Domain.Opportunities.Stakeholders;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Application.Modules.Opportunities.Stakeholders;

public sealed class OpportunityStakeholderService : IOpportunityStakeholderService
{
    private readonly IOpportunityStakeholderRepository _repository;

    public OpportunityStakeholderService(IOpportunityStakeholderRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<OpportunityStakeholderDto>?> ListAsync(Guid opportunityId, CancellationToken ct)
    {
        if (await _repository.GetOpportunityAsync(opportunityId, ct) is null)
            return null;

        return await _repository.ListAsync(opportunityId, ct);
    }

    public async Task<OpportunityStakeholderDto?> AddAsync(
        Guid opportunityId,
        OpportunityStakeholderUpsertRequest request,
        CancellationToken ct)
    {
        var opportunity = await _repository.GetOpportunityAsync(opportunityId, ct);
        if (opportunity is null)
            return null;

        if (!await _repository.ContactBelongsToCompanyAsync(request.contactId, opportunity.CompanyId, ct))
            throw new DomainException("O contato precisa pertencer à empresa da oportunidade.");

        var existing = await _repository.TrackedListAsync(opportunityId, ct);
        if (existing.Any(x => x.ContactId == request.contactId))
            throw new DomainException("Esta pessoa já participa do negócio.");

        var stakeholder = OpportunityStakeholder.Create(
            opportunityId,
            request.contactId,
            request.role,
            isPrimary: false,
            request.notes);

        await _repository.AddAsync(stakeholder, ct);

        if (request.isPrimary || existing.Count == 0)
            Promote(stakeholder, existing, opportunity);

        await _repository.SaveChangesAsync(ct);

        return await _repository.GetDtoAsync(opportunityId, stakeholder.Id, ct);
    }

    public async Task<OpportunityStakeholderDto?> UpdateAsync(
        Guid opportunityId,
        Guid stakeholderId,
        OpportunityStakeholderUpsertRequest request,
        CancellationToken ct)
    {
        var opportunity = await _repository.GetOpportunityAsync(opportunityId, ct);
        if (opportunity is null)
            return null;

        var stakeholder = await _repository.GetAsync(opportunityId, stakeholderId, ct);
        if (stakeholder is null)
            return null;

        stakeholder.Update(request.role, request.notes);

        if (request.isPrimary)
        {
            var existing = await _repository.TrackedListAsync(opportunityId, ct);
            Promote(stakeholder, existing, opportunity);
        }

        await _repository.SaveChangesAsync(ct);

        return await _repository.GetDtoAsync(opportunityId, stakeholder.Id, ct);
    }

    public async Task<bool> RemoveAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct)
    {
        var opportunity = await _repository.GetOpportunityAsync(opportunityId, ct);
        if (opportunity is null)
            return false;

        var stakeholder = await _repository.GetAsync(opportunityId, stakeholderId, ct);
        if (stakeholder is null)
            return false;

        await _repository.RemoveAsync(stakeholder, ct);

        if (stakeholder.IsPrimary)
            opportunity.ClearPrimaryContact();

        await _repository.SaveChangesAsync(ct);
        return true;
    }

    private static void Promote(
        OpportunityStakeholder stakeholder,
        IReadOnlyCollection<OpportunityStakeholder> existing,
        Domain.Opportunities.Opportunity opportunity)
    {
        foreach (var other in existing.Where(x => x.Id != stakeholder.Id && x.IsPrimary))
            other.Demote();

        stakeholder.Promote();

        opportunity.ReassignPrimaryContact(stakeholder.ContactId);
    }
}
