using BeTre.Leads.Domain.RateCard;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class LaborRoleConfiguration : IEntityTypeConfiguration<LaborRole>
{
    public void Configure(EntityTypeBuilder<LaborRole> b)
    {
        b.ToTable("LaborRoles", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(160)
            .IsRequired();

        b.Property(x => x.Level).HasMaxLength(80);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.IsActive).HasDefaultValue(true);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("UX_LaborRoles_Name");

        b.HasIndex(x => x.IsActive)
            .HasDatabaseName("IX_LaborRoles_IsActive");
    }
}
