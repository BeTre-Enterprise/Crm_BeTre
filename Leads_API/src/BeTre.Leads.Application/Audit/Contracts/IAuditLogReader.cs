using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;

namespace BeTre.Leads.Application.Audit.Contracts;

public interface IAuditLogReader
{
    Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQueryRequest request, CancellationToken ct);
    Task<AuditLogDto?> GetByIdAsync(Guid id, CancellationToken ct);
}
