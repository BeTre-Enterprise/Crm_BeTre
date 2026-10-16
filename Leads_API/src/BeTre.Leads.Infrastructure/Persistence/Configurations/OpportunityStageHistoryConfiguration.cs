using BeTre.Leads.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityStageHistoryConfiguration : IEntityTypeConfiguration<OpportunityStageHistory>
{
    public void Configure(EntityTypeBuilder<OpportunityStageHistory> b)
    {
        b.ToTable("OpportunityStageHistory", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.ToStageId).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(500);
        b.Property(x => x.ChangedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.OpportunityId)
            .HasDatabaseName("IX_OpportunityStageHistory_OpportunityId");

        b.HasIndex(x => new { x.OpportunityId, x.ChangedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_OpportunityStageHistory_OpportunityId_ChangedAt");

        b.HasIndex(x => x.ToStageId)
            .HasDatabaseName("IX_OpportunityStageHistory_ToStageId");

        b.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<OpportunityStage>()
            .WithMany()
            .HasForeignKey(x => x.FromStageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<OpportunityStage>()
            .WithMany()
            .HasForeignKey(x => x.ToStageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.ChangedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
