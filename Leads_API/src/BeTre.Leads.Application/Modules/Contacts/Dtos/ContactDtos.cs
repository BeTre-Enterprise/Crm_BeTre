using BeTre.Leads.Application.Common.Contracts;

namespace BeTre.Leads.Application.Modules.Contacts.Dtos;

public sealed record ContactListRequest(
    int page = 1,
    int pageSize = 20,
    string? query = null,
    Guid? companyId = null,
    Guid? ownerId = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record ContactUpsertRequest(
    Guid companyId,
    string name,
    string? email,
    IReadOnlyCollection<string>? additionalEmails,
    string? phone,
    string? whatsApp,
    string? title,
    bool isPrimary,
    string? notes,
    Guid? ownerUserId,
    byte[]? rowVersion = null);

public sealed record ContactDto(
    Guid Id,
    Guid CompanyId,
    string Name,
    string? Email,
    IReadOnlyList<string> AdditionalEmails,
    string? Phone,
    string? WhatsApp,
    string? Title,
    bool IsPrimary,
    string? Notes,
    Guid? OwnerUserId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion);
