using BeTre.Leads.Application.Auth.Dtos;

namespace BeTre.Leads.Application.Auth.Contracts;

public interface IJwtTokenService
{
    LoginResponse CreateToken(AuthUserDto user);
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
    DateTime GetRefreshTokenExpiresAt();
}
