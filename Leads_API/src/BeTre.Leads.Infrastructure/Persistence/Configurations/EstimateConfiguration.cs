using BeTre.Leads.Domain.Estimates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class EstimateConfiguration : IEntityTypeConfiguration<Estimate>
{
    public void Configure(EntityTypeBuilder<Estimate> b)
    {
        b.ToTable("Estimates", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.Version).IsRequired();

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Notes).HasMaxLength(4000);
        b.Property(x => x.ValidUntil);
        b.Property(x => x.TotalHours).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.TotalCost).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("BRL").IsRequired();
        b.Property(x => x.MarkupPercent).HasColumnType("decimal(9,4)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.GrossPrice).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.AdjustmentAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.FinalPrice).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.TotalPrice).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasQueryFilter(x => !x.IsDeleted);

        b.HasIndex(x => x.OpportunityId)
            .HasDatabaseName("IX_Estimates_OpportunityId");

        b.HasIndex(x => x.Status)
            .HasDatabaseName("IX_Estimates_Status");

        b.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Estimates_IsDeleted");

        b.HasIndex(x => new { x.OpportunityId, x.Version })
            .IsUnique()
            .HasDatabaseName("UX_Estimates_OpportunityId_Version");

        b.HasOne<BeTre.Leads.Domain.Opportunities.Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.EstimateId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Assumptions)
            .WithOne()
            .HasForeignKey(x => x.EstimateId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.OutOfScope)
            .WithOne()
            .HasForeignKey(x => x.EstimateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
