using BeTre.Leads.Domain.Estimates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class EstimateAssumptionConfiguration : IEntityTypeConfiguration<EstimateAssumption>
{
    public void Configure(EntityTypeBuilder<EstimateAssumption> b)
    {
        b.ToTable("EstimateAssumptions", "crm");

        b.HasKey(x => x.Id);
        b.Property(x => x.EstimateId).IsRequired();
        b.Property(x => x.Text).HasMaxLength(1000).IsRequired();

        b.HasIndex(x => x.EstimateId)
            .HasDatabaseName("IX_EstimateAssumptions_EstimateId");
    }
}
