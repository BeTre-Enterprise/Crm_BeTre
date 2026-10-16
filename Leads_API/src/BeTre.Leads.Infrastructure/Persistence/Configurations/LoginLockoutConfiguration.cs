using BeTre.Leads.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class LoginLockoutConfiguration : IEntityTypeConfiguration<LoginLockout>
{
    public void Configure(EntityTypeBuilder<LoginLockout> b)
    {
        b.ToTable("AuthLoginLockouts", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.EmailHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.LastIpAddress).HasMaxLength(64);
        b.Property(x => x.WindowStartedAtUtc).IsRequired();
        b.Property(x => x.CreatedAtUtc).IsRequired();
        b.Property(x => x.UpdatedAtUtc).IsRequired();
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasIndex(x => x.EmailHash)
            .IsUnique()
            .HasDatabaseName("UX_AuthLoginLockouts_EmailHash");
        b.HasIndex(x => x.LockedUntilUtc)
            .HasDatabaseName("IX_AuthLoginLockouts_LockedUntilUtc");
    }
}
