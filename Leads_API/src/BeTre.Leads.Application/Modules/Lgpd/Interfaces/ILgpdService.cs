using BeTre.Leads.Application.Modules.Lgpd.Dtos;

namespace BeTre.Leads.Application.Modules.Lgpd.Interfaces;

public interface ILgpdService
{
    Task<DataSubjectExportResponse> ExportByEmailAsync(string email, CancellationToken ct);

    Task<LgpdAnonymizeResponse> AnonymizeAsync(LgpdAnonymizeRequest request, CancellationToken ct);

    IReadOnlyCollection<LgpdRetentionPolicyDto> GetRetentionPolicies();
}
