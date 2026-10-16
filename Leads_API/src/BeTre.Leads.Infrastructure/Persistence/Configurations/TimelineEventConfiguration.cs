using BeTre.Leads.Domain.Timeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class TimelineEventConfiguration : IEntityTypeConfiguration<TimelineEvent>
{
    public void Configure(EntityTypeBuilder<TimelineEvent> b)
    {
        b.ToTable("TimelineEvents", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.SubjectType).HasMaxLength(40).IsRequired();
        b.Property(x => x.Type).HasMaxLength(60).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Summary).HasMaxLength(4000);
        b.Property(x => x.Channel).HasMaxLength(40);
        b.Property(x => x.MetadataJson).HasMaxLength(4000);
        b.Property(x => x.SourceEventId).HasMaxLength(200);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => new { x.SubjectType, x.SubjectId, x.OccurredAt })
            .HasDatabaseName("IX_TimelineEvents_Subject_OccurredAt");

        b.HasIndex(x => new { x.CompanyId, x.OccurredAt })
            .HasDatabaseName("IX_TimelineEvents_Company_OccurredAt")
            .HasFilter("\"CompanyId\" IS NOT NULL");

        b.HasIndex(x => new { x.ContactId, x.OccurredAt })
            .HasDatabaseName("IX_TimelineEvents_Contact_OccurredAt")
            .HasFilter("\"ContactId\" IS NOT NULL");

        b.HasIndex(x => new { x.OpportunityId, x.OccurredAt })
            .HasDatabaseName("IX_TimelineEvents_Opportunity_OccurredAt")
            .HasFilter("\"OpportunityId\" IS NOT NULL");

        b.HasIndex(x => new { x.LeadId, x.OccurredAt })
            .HasDatabaseName("IX_TimelineEvents_Lead_OccurredAt")
            .HasFilter("\"LeadId\" IS NOT NULL");

        b.HasIndex(x => x.SourceEventId)
            .IsUnique()
            .HasDatabaseName("UX_TimelineEvents_SourceEventId")
            .HasFilter("\"SourceEventId\" IS NOT NULL");

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.CommercialRecords.AttachmentMetadata>()
            .WithMany()
            .HasForeignKey(x => x.AttachmentId)
            .OnDelete(DeleteBehavior.SetNull);

    }
}
