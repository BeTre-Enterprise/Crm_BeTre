using BeTre.Leads.Application.Auth;
using BeTre.Leads.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public static readonly Guid AdminId = Guid.Parse("8d8ab66d-b0e8-4ec8-b27b-f0efac8f05b1");
    public static readonly Guid GestorComercialId = Guid.Parse("f950088b-3c78-40fc-90a1-bb912c971a9c");
    public static readonly Guid ComercialId = Guid.Parse("cb9d631f-9bb1-459a-8770-ec8b49021f00");
    public static readonly Guid LeituraId = Guid.Parse("42ebd966-a4d2-43cf-bcc1-026239e3fbe3");

    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Roles", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(40)
            .IsRequired();

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("UX_Roles_Name");

        b.HasData(
            new Role(AdminId, AuthRoles.Admin),
            new Role(GestorComercialId, AuthRoles.GestorComercial),
            new Role(ComercialId, AuthRoles.Comercial),
            new Role(LeituraId, AuthRoles.Leitura));
    }
}
