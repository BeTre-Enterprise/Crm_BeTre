using BeTre.Leads.Application.DTOs;

namespace BeTre.Leads.Application.UseCases.CreateLead;

public interface ICreateLeadHandler
{
    Task<LeadCreateResponse> Handle(LeadCreateRequest req, CancellationToken ct);
}
