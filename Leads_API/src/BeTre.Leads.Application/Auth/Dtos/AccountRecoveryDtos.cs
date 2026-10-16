namespace BeTre.Leads.Application.Auth.Dtos;

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string Password);

public sealed record AccessRequest(
    string Name,
    string Email,
    string? Company,
    string? Message);
