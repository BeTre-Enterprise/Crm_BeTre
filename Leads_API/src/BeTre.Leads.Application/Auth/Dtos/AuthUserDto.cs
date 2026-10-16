namespace BeTre.Leads.Application.Auth.Dtos;

public sealed record AuthUserDto(
    Guid Id,
    string Name,
    string Email,
    string[] Roles,
    bool IsActive,
    IReadOnlyDictionary<string, string> Capabilities);
