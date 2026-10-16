using BeTre.Leads.Domain.Auth;

namespace BeTre.Leads.Application.Auth.Contracts;

public interface IPasswordHashService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string password);
}
