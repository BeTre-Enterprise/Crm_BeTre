using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Leads.Scoring;

namespace BeTre.Leads.Application.Modules.Leads.Scoring;

public interface ILeadScoringService
{

    Task<LeadScore> RescoreAsync(Lead lead, CancellationToken ct);

    Task<LeadScore> ExplainAsync(Lead lead, CancellationToken ct);
}
