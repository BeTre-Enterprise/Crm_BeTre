using BeTre.Leads.Domain.Communication.Automation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommunicationDeliveryConfiguration : IEntityTypeConfiguration<CommunicationDelivery>
{
    public void Configure(EntityTypeBuilder<CommunicationDelivery> b)
    {
        b.ToTable("CommunicationDeliveries", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.RuleId).IsRequired();
        b.Property(x => x.TemplateId).IsRequired();
        b.Property(x => x.TemplateRevisionNumber);
        b.Property(x => x.ContactId).IsRequired();
        b.Property(x => x.CompanyId);
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.SkipReason).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.FailureKind).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Attempts);
        b.Property(x => x.OccurrenceYear);
        b.Property(x => x.ScheduledFor);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.SentAt);
        b.Property(x => x.UpdatedAt);

        b.Property(x => x.IdempotencyKey)
            .HasMaxLength(CommunicationDelivery.MaxIdempotencyKeyLength)
            .IsRequired();

        b.HasIndex(x => x.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("UX_CommunicationDeliveries_IdempotencyKey");

        b.HasOne<Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<AutomationRule>()
            .WithMany()
            .HasForeignKey(x => x.RuleId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.Status, x.ScheduledFor })
            .HasDatabaseName("IX_CommunicationDeliveries_Status_ScheduledFor");

        b.HasIndex(x => x.ContactId).HasDatabaseName("IX_CommunicationDeliveries_ContactId");
    }
}
