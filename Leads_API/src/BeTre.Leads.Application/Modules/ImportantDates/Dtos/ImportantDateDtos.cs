using BeTre.Leads.Domain.ImportantDates;

namespace BeTre.Leads.Application.Modules.ImportantDates.Dtos;

public sealed record ImportantDateDto(
    Guid id,
    Guid? contactId,
    Guid? companyId,
    ImportantDateType type,
    int day,
    int month,
    int? year,
    string? label,
    string? source,
    bool isActive,

    DateOnly nextOccurrence,
    DateTime createdAt,
    DateTime? updatedAt);

public sealed record ImportantDateUpsertRequest(
    ImportantDateType type,
    int day,
    int month,
    int? year,
    string? label,
    string? source);
