using BeTre.Leads.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        b.Property(x => x.Email)
            .HasMaxLength(254)
            .IsRequired();

        b.Property(x => x.PasswordHash)
            .HasMaxLength(500)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(true);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);

        b.HasIndex(x => x.Email)
            .IsUnique()
            .HasDatabaseName("UX_Users_Email");
    }
}
