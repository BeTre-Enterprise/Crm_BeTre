using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Auth;

public static class AuthSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AuthSeeder");

        if (await db.Users.AnyAsync(ct))
        {
            logger.LogDebug("Seed pulado: ja existem usuarios.");
            return;
        }

        await EnsureRolesAsync(db, ct);

        var email = configuration["SEED_ADMIN_EMAIL"];
        var password = configuration["SEED_ADMIN_PASSWORD"];
        var name = configuration["SEED_ADMIN_NAME"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Seed de roles concluido. Admin nao criado (SEED_ADMIN_EMAIL/PASSWORD ausentes).");
            return;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var adminRole = await db.Roles.SingleAsync(x => x.Name == AuthRoles.Admin, ct);

        var user = User.Create(
            string.IsNullOrWhiteSpace(name) ? "Admin" : name.Trim(),
            normalizedEmail,
            "pending");

        var hash = passwords.HashPassword(user, password);
        user = User.Create(user.Name, user.Email, hash);
        user.AddRole(adminRole);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed inicial concluido. Admin criado. Email={Email}", normalizedEmail);
    }

    private static async Task EnsureRolesAsync(LeadsDbContext db, CancellationToken ct)
    {
        var roles = new[]
        {
            new Role(RoleConfiguration.AdminId, AuthRoles.Admin),
            new Role(RoleConfiguration.GestorComercialId, AuthRoles.GestorComercial),
            new Role(RoleConfiguration.ComercialId, AuthRoles.Comercial),
            new Role(RoleConfiguration.LeituraId, AuthRoles.Leitura)
        };

        foreach (var role in roles)
        {
            if (!await db.Roles.AnyAsync(x => x.Name == role.Name, ct))
                db.Roles.Add(role);
        }

        await db.SaveChangesAsync(ct);
    }
}
