using BeTre.Leads.Domain.ServiceCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ServiceCatalogItemConfiguration : IEntityTypeConfiguration<ServiceCatalogItem>
{
    public void Configure(EntityTypeBuilder<ServiceCatalogItem> b)
    {
        b.ToTable("ServiceCatalogItems", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Code)
            .HasMaxLength(40)
            .IsRequired();

        b.Property(x => x.Name)
            .HasMaxLength(160)
            .IsRequired();

        b.Property(x => x.Category)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        b.Property(x => x.Description).HasMaxLength(2000);

        b.Property(x => x.DefaultUnit)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.Tags).HasMaxLength(500);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);

        b.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("UX_ServiceCatalogItems_Code");

        b.HasIndex(x => x.Category)
            .HasDatabaseName("IX_ServiceCatalogItems_Category");

        b.HasIndex(x => x.IsActive)
            .HasDatabaseName("IX_ServiceCatalogItems_IsActive");

        b.HasIndex(x => new { x.Category, x.IsActive })
            .HasDatabaseName("IX_ServiceCatalogItems_Category_IsActive");
    }
}
