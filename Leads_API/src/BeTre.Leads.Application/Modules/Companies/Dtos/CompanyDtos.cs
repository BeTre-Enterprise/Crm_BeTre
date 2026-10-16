using BeTre.Leads.Application.Common.Contracts;

namespace BeTre.Leads.Application.Modules.Companies.Dtos;

public sealed record CompanyListRequest(
    int page = 1,
    int pageSize = 20,
    string? query = null,
    Guid? ownerId = null,
    bool? isArchived = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record CompanyUpsertRequest(
    string name,
    string? tradeName,
    string? cnpj,
    string? website,
    string? industry,
    string? sizeRange,
    string? notes,
    Guid? ownerUserId,
    byte[]? rowVersion = null);

public sealed record CompanyDto(
    Guid Id,
    string Name,
    string? TradeName,
    string? Cnpj,
    string? Website,
    string? Industry,
    string? SizeRange,
    string? Notes,
    Guid? OwnerUserId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool IsArchived,
    byte[] RowVersion);
