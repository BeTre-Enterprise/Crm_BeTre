using BeTre.Leads.Application.Audit.Dtos;

namespace BeTre.Leads.Application.Audit.Contracts;

public interface IAuditWriter
{
    Task WriteAsync(AuditWriteRequest request, CancellationToken ct);
}
