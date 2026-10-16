namespace BeTre.Leads.Application.Auth.Dtos;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, AuthUserDto User);
