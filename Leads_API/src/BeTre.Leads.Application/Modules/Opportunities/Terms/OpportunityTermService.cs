using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Application.Modules.Opportunities.Terms;

public sealed class OpportunityTermService : IOpportunityTermService
{
    private readonly IOpportunityTermRepository _repository;

    public OpportunityTermService(IOpportunityTermRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<OpportunityTermDto>?> ListAsync(Guid opportunityId, CancellationToken ct)
    {
        if (!await _repository.OpportunityExistsAsync(opportunityId, ct))
            return null;

        var terms = await _repository.ListAsync(opportunityId, ct);
        return terms.Select(Map).ToList();
    }

    public async Task<OpportunityCommercialSummaryDto?> SummarizeAsync(Guid opportunityId, CancellationToken ct)
    {
        if (!await _repository.OpportunityExistsAsync(opportunityId, ct))
            return null;

        var terms = await _repository.ListAsync(opportunityId, ct);
        var probability = await _repository.ProbabilityAsync(opportunityId, ct);

        return OpportunityCommercialSummaryDto.From(
            OpportunityCommercialMetrics.Summarize(terms, probability));
    }

    public async Task<OpportunityTermDto?> CreateAsync(Guid opportunityId, OpportunityTermUpsertRequest request, CancellationToken ct)
    {
        if (!await _repository.OpportunityExistsAsync(opportunityId, ct))
            return null;

        var term = request.nature switch
        {
            OpportunityTermNature.OneTime => OpportunityTerm.OneTime(
                opportunityId,
                request.label,
                RequireAmount(request.amount),
                request.currency,
                request.startDate,
                request.description,
                request.sortOrder),

            OpportunityTermNature.Recurring => OpportunityTerm.Recurring(
                opportunityId,
                request.label,
                RequireAmount(request.amount),
                RequireFrequency(request.frequency),
                request.intervalMonths,
                request.startDate,
                request.endDate,
                request.cycleCount,
                request.isIndefinite,
                request.currency,
                request.description,
                request.sortOrder),

            OpportunityTermNature.NonFinancial => OpportunityTerm.NonFinancial(
                opportunityId,
                request.label,
                RequireCounterpart(request.counterpart),
                request.description ?? string.Empty,
                request.startDate,
                request.endDate,
                request.sortOrder),

            _ => throw new DomainException("Natureza de termo desconhecida.")
        };

        await _repository.AddAsync(term, ct);
        await _repository.SaveChangesAsync(ct);
        return Map(term);
    }

    public async Task<OpportunityTermDto?> UpdateAsync(Guid opportunityId, Guid termId, OpportunityTermUpsertRequest request, CancellationToken ct)
    {
        var term = await _repository.GetAsync(opportunityId, termId, ct);
        if (term is null)
            return null;

        switch (request.nature)
        {
            case OpportunityTermNature.OneTime:
                term.UpdateAsOneTime(
                    request.label,
                    RequireAmount(request.amount),
                    request.currency,
                    request.startDate,
                    request.description,
                    request.sortOrder);
                break;

            case OpportunityTermNature.Recurring:
                term.UpdateAsRecurring(
                    request.label,
                    RequireAmount(request.amount),
                    RequireFrequency(request.frequency),
                    request.intervalMonths,
                    request.startDate,
                    request.endDate,
                    request.cycleCount,
                    request.isIndefinite,
                    request.currency,
                    request.description,
                    request.sortOrder);
                break;

            case OpportunityTermNature.NonFinancial:
                term.UpdateAsNonFinancial(
                    request.label,
                    RequireCounterpart(request.counterpart),
                    request.description ?? string.Empty,
                    request.startDate,
                    request.endDate,
                    request.sortOrder);
                break;

            default:
                throw new DomainException("Natureza de termo desconhecida.");
        }

        await _repository.SaveChangesAsync(ct);
        return Map(term);
    }

    public async Task<bool> DeleteAsync(Guid opportunityId, Guid termId, CancellationToken ct)
    {
        var term = await _repository.GetAsync(opportunityId, termId, ct);
        if (term is null)
            return false;

        await _repository.RemoveAsync(term, ct);
        await _repository.SaveChangesAsync(ct);
        return true;
    }

    private static decimal RequireAmount(decimal? amount) =>
        amount ?? throw new DomainException("Um termo financeiro precisa de valor.");

    private static OpportunityTermFrequency RequireFrequency(OpportunityTermFrequency? frequency) =>
        frequency ?? throw new DomainException("Um termo recorrente precisa de frequência.");

    private static OpportunityTermCounterpart RequireCounterpart(OpportunityTermCounterpart? counterpart) =>
        counterpart ?? throw new DomainException("Um termo sem cobrança precisa do tipo de contrapartida.");

    private static OpportunityTermDto Map(OpportunityTerm term) => new(
        term.Id,
        term.OpportunityId,
        term.Label,
        term.Nature,
        term.Amount,
        term.Currency,
        term.Frequency,
        term.IntervalMonths,
        term.PeriodInMonths(),
        term.StartDate,
        term.EndDate,
        term.CycleCount,
        term.IsIndefinite,
        term.Counterpart,
        term.Description,
        term.SortOrder,
        term.CreatedAt,
        term.UpdatedAt);
}
