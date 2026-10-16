using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Domain.Auth;
using Microsoft.AspNetCore.Identity;

namespace BeTre.Leads.Infrastructure.Auth;

internal sealed class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
