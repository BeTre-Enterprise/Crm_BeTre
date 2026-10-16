namespace BeTre.Leads.Application.Auth.Dtos;

public sealed record AuthResult(LoginResponse Response, string RefreshToken, DateTime RefreshTokenExpiresAt);
