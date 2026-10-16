using BeTre.Leads.Domain.Activities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> b)
    {
        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            value => value,
            value => value.HasValue
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                : value);
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        b.ToTable("Activities", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Subject)
            .HasMaxLength(180)
            .IsRequired();

        b.Property(x => x.Body).HasMaxLength(4000);

        b.Property(x => x.CustomLabel).HasMaxLength(60);

        b.Property(x => x.Priority)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ActivityPriority.Normal)
            .HasSentinel((ActivityPriority)(-1));

        b.Property(x => x.Outcome)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.OutcomeNotes).HasMaxLength(2000);
        b.Property(x => x.CancellationReason).HasMaxLength(500);

        b.Property(x => x.TimeZoneId).HasMaxLength(60);

        b.Property(x => x.IsAllDay).HasDefaultValue(false);

        b.Property(x => x.Recurrence)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ActivityRecurrence.None);

        b.Property(x => x.RecurrenceInterval).HasDefaultValue(1);
        b.Property(x => x.SeriesSequence).HasDefaultValue(0);

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ActivityStatus.Open);

        b.Property(x => x.OccurredAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.StartAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.DueAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.EndAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.CompletedAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.CancelledAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.RecurrenceUntil).HasConversion(nullableUtcConverter);
        b.Property(x => x.UpdatedAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.DeletedAt).HasConversion(nullableUtcConverter);

        b.Property(x => x.CreatedAt)
            .HasConversion(utcConverter)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasIndex(x => x.Type).HasDatabaseName("IX_Activities_Type");
        b.HasIndex(x => x.Status).HasDatabaseName("IX_Activities_Status");
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_Activities_OwnerUserId");
        b.HasIndex(x => x.CompanyId).HasDatabaseName("IX_Activities_CompanyId");
        b.HasIndex(x => x.ContactId).HasDatabaseName("IX_Activities_ContactId");
        b.HasIndex(x => x.OpportunityId).HasDatabaseName("IX_Activities_OpportunityId");
        b.HasIndex(x => x.LeadId).HasDatabaseName("IX_Activities_LeadId");
        b.HasIndex(x => x.IsDeleted).HasDatabaseName("IX_Activities_IsDeleted");
        b.HasIndex(x => new { x.Status, x.DueAt }).HasDatabaseName("IX_Activities_Status_DueAt");
        b.HasIndex(x => new { x.OwnerUserId, x.Status, x.DueAt }).HasDatabaseName("IX_Activities_Owner_Status_DueAt");

        b.HasIndex(x => new { x.OwnerUserId, x.Status, x.StartAt })
            .HasDatabaseName("IX_Activities_Owner_Status_StartAt");

        b.HasIndex(x => x.Priority).HasDatabaseName("IX_Activities_Priority");

        b.HasIndex(x => new { x.SeriesId, x.SeriesSequence })
            .HasDatabaseName("UX_Activities_SeriesId_SeriesSequence")
            .IsUnique()
            .HasFilter("\"SeriesId\" IS NOT NULL");

        b.HasIndex(x => x.CompletedByUserId).HasDatabaseName("IX_Activities_CompletedByUserId");

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.CompletedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Opportunities.Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Leads.Lead>()
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
