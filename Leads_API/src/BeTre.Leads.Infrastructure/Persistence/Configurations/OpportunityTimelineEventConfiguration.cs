using BeTre.Leads.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityTimelineEventConfiguration : IEntityTypeConfiguration<OpportunityTimelineEvent>
{
    public void Configure(EntityTypeBuilder<OpportunityTimelineEvent> b)
    {
        b.ToTable("OpportunityTimelineEvents", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Type).HasMaxLength(40).IsRequired();
        b.Property(x => x.Title).HasMaxLength(160).IsRequired();
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.Channel).HasMaxLength(40);
        b.Property(x => x.MetadataJson).HasMaxLength(4000);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => new { x.OpportunityId, x.OccurredAt })
            .HasDatabaseName("IX_OpportunityTimelineEvents_Opportunity_OccurredAt");

        b.HasIndex(x => x.AuthorUserId)
            .HasDatabaseName("IX_OpportunityTimelineEvents_AuthorUserId");

        b.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.CommercialRecords.AttachmentMetadata>()
            .WithMany()
            .HasForeignKey(x => x.AttachmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
