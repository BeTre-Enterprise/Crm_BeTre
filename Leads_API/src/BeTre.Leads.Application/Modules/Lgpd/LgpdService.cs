using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Lgpd.Dtos;
using BeTre.Leads.Application.Modules.Lgpd.Interfaces;
using BeTre.Leads.Domain.Shared.ValueObjects;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Lgpd;

public sealed class LgpdService : ILgpdService
{
    private readonly ILgpdRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<LgpdAnonymizeRequest> _anonymizeValidator;

    public LgpdService(
        ILgpdRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<LgpdAnonymizeRequest> anonymizeValidator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _anonymizeValidator = anonymizeValidator;
    }

    public async Task<DataSubjectExportResponse> ExportByEmailAsync(string email, CancellationToken ct)
    {
        var normalizedEmail = NormalizeEmail(email);
        var result = await _repo.ExportByEmailAsync(normalizedEmail, ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LgpdDataSubjectExport,
            EntityType: "Lgpd",
            EntityId: HashEmail(normalizedEmail),
            MetadataJson: JsonSerializer.Serialize(new
            {
                emailHash = HashEmail(normalizedEmail),
                result.found,
                result.summary
            })), ct);

        return result;
    }

    public async Task<LgpdAnonymizeResponse> AnonymizeAsync(LgpdAnonymizeRequest request, CancellationToken ct)
    {
        await _anonymizeValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = NormalizeEmail(request.email);
        var scope = request.scope ?? new LgpdAnonymizeScope();

        var counts = await _uow.ExecuteInTransactionAsync(async token =>
        {
            var anonymized = await _repo.AnonymizeByEmailAsync(normalizedEmail, scope, token);
            await _uow.CommitAsync(token);
            return anonymized;
        }, ct);

        var emailHash = HashEmail(normalizedEmail);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LgpdAnonymize,
            EntityType: "Lgpd",
            EntityId: emailHash,
            MetadataJson: JsonSerializer.Serialize(new
            {
                emailHash,
                reasonLength = request.reason.Trim().Length,
                scope,
                counts
            })), ct);

        return new LgpdAnonymizeResponse(
            emailHash,
            counts.leads > 0 || counts.contacts > 0 || counts.activities > 0,
            counts,
            request.reason.Trim());
    }

    public IReadOnlyCollection<LgpdRetentionPolicyDto> GetRetentionPolicies()
    {
        return _repo.GetRetentionPolicies();
    }

    private static string NormalizeEmail(string email) => Email.Create(email).Value;

    public static string HashEmail(string normalizedEmail)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

}
