using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Leads.Scoring;

namespace BeTre.Leads.Application.Modules.Leads.Scoring;

public sealed class LeadScoringService : ILeadScoringService
{
    private readonly ICommercialSourceRepository _sources;
    private readonly ILeadRepository _leads;

    public LeadScoringService(ICommercialSourceRepository sources, ILeadRepository leads)
    {
        _sources = sources;
        _leads = leads;
    }

    public async Task<LeadScore> RescoreAsync(Lead lead, CancellationToken ct)
    {
        var (sourceCode, lastInteraction) = await ResolveSignalsAsync(lead, ct);
        return lead.RecalculateScore(sourceCode, lastInteraction, DateTime.UtcNow);
    }

    public async Task<LeadScore> ExplainAsync(Lead lead, CancellationToken ct)
    {
        var (sourceCode, lastInteraction) = await ResolveSignalsAsync(lead, ct);

        return LeadScoringPolicy.Evaluate(new LeadScoringInput(
            SourceCode: sourceCode,
            Phone: lead.Phone,
            Company: lead.Company,
            Service: lead.Service,
            Subject: lead.Subject,
            Message: lead.Message,
            SpamScore: lead.SpamScore,
            CreatedAtUtc: lead.CreatedAt,
            LastInteractionAtUtc: lastInteraction,
            NowUtc: DateTime.UtcNow));
    }

    private async Task<(string? SourceCode, DateTime? LastInteraction)> ResolveSignalsAsync(
        Lead lead,
        CancellationToken ct)
    {
        string? sourceCode = null;
        if (lead.SourceId is Guid sourceId)
        {

            var source = await _sources.GetByIdAsync(sourceId, tracking: false, ct);
            sourceCode = source?.Code;
        }

        var lastInteraction = await _leads.LastInteractionAtAsync(lead.Id, ct);
        return (sourceCode, lastInteraction);
    }
}
