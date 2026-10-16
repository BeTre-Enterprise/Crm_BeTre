using BeTre.Leads.Domain.Estimates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class EstimateOutOfScopeConfiguration : IEntityTypeConfiguration<EstimateOutOfScope>
{
    public void Configure(EntityTypeBuilder<EstimateOutOfScope> b)
    {
        b.ToTable("EstimateOutOfScope", "crm");

        b.HasKey(x => x.Id);
        b.Property(x => x.EstimateId).IsRequired();
        b.Property(x => x.Text).HasMaxLength(1000).IsRequired();

        b.HasIndex(x => x.EstimateId)
            .HasDatabaseName("IX_EstimateOutOfScope_EstimateId");
    }
}
