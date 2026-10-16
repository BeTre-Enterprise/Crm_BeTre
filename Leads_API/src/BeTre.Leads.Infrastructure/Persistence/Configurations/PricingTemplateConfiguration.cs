using BeTre.Leads.Domain.Pricing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class PricingTemplateConfiguration : IEntityTypeConfiguration<PricingTemplate>
{
    public void Configure(EntityTypeBuilder<PricingTemplate> b)
    {
        b.ToTable("PricingTemplates", "crm");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(160).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("BRL").IsRequired();
        b.Property(x => x.DefaultMarkupPercent).HasColumnType("decimal(9,4)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.DefaultDiscountAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.DefaultAdjustmentAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.UpdatedAt);
        b.HasIndex(x => x.Name).HasDatabaseName("IX_PricingTemplates_Name");
        b.HasIndex(x => x.IsActive).HasDatabaseName("IX_PricingTemplates_IsActive");
    }
}
