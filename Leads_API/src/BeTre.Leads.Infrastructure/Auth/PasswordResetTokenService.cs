using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Domain.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BeTre.Leads.Infrastructure.Auth;

internal sealed class PasswordResetTokenService : IPasswordResetTokenService
{
    private const string Purpose = "password-reset";
    private readonly JwtSettings _settings;

    public PasswordResetTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public string Create(User user)
    {
        var now = DateTime.UtcNow;
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret)),
            SecurityAlgorithms.HmacSha256);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash)));
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims:
            [
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new("purpose", Purpose),
                new("pwd", fingerprint)
            ],
            notBefore: now,
            expires: now.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public PasswordResetTokenPayload? Validate(string token)
    {
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = !string.IsNullOrWhiteSpace(_settings.Issuer),
                ValidIssuer = _settings.Issuer,
                ValidateAudience = !string.IsNullOrWhiteSpace(_settings.Audience),
                ValidAudience = _settings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            }, out _);

            var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (principal.FindFirstValue("purpose") != Purpose ||
                !Guid.TryParse(subject, out var userId))
                return null;

            var fingerprint = principal.FindFirstValue("pwd");
            return string.IsNullOrWhiteSpace(fingerprint)
                ? null
                : new PasswordResetTokenPayload(userId, fingerprint);
        }
        catch
        {
            return null;
        }
    }
}
