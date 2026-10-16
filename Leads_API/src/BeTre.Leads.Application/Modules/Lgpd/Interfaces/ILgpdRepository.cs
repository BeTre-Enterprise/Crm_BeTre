using BeTre.Leads.Application.Modules.Lgpd.Dtos;

namespace BeTre.Leads.Application.Modules.Lgpd.Interfaces;

public interface ILgpdRepository
{
    Task<DataSubjectExportResponse> ExportByEmailAsync(string normalizedEmail, CancellationToken ct);

    Task<LgpdAnonymizeCounts> AnonymizeByEmailAsync(string normalizedEmail, LgpdAnonymizeScope scope, CancellationToken ct);

    IReadOnlyCollection<LgpdRetentionPolicyDto> GetRetentionPolicies();
}
