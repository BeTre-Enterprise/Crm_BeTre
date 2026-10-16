using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.RateCard;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class EstimateLineConfiguration : IEntityTypeConfiguration<EstimateLine>
{
    public void Configure(EntityTypeBuilder<EstimateLine> b)
    {
        b.ToTable("EstimateLines", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.EstimateId).IsRequired();
        b.Property(x => x.LaborRoleId).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);

        b.Property(x => x.LaborRoleName).HasMaxLength(200);
        b.Property(x => x.LaborRoleLevel).HasMaxLength(100);

        b.Property(x => x.Hours).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.HourlyRateSnapshot).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.LineTotal).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.SortOrder).HasDefaultValue(0).IsRequired();

        b.HasIndex(x => new { x.EstimateId, x.SortOrder })
            .HasDatabaseName("IX_EstimateLines_Estimate_SortOrder");

        b.HasIndex(x => x.EstimateId)
            .HasDatabaseName("IX_EstimateLines_EstimateId");

        b.HasIndex(x => x.LaborRoleId)
            .HasDatabaseName("IX_EstimateLines_LaborRoleId");

        b.HasOne<LaborRole>()
            .WithMany()
            .HasForeignKey(x => x.LaborRoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
