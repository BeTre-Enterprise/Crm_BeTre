using BeTre.Leads.Domain.Auth;

namespace BeTre.Leads.Application.Auth.Contracts;

public interface IPasswordResetTokenService
{
    string Create(User user);
    PasswordResetTokenPayload? Validate(string token);
}

public sealed record PasswordResetTokenPayload(Guid UserId, string PasswordFingerprint);
