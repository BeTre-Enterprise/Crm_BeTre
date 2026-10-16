using BeTre.Leads.Domain.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommunicationPreferenceChangeConfiguration
    : IEntityTypeConfiguration<CommunicationPreferenceChange>
{
    public void Configure(EntityTypeBuilder<CommunicationPreferenceChange> b)
    {
        b.ToTable("CommunicationPreferenceChanges", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.ContactId).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.PreviousState).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.LegalBasis).HasMaxLength(CommunicationPreference.MaxLegalBasisLength);
        b.Property(x => x.Evidence).HasMaxLength(CommunicationPreference.MaxEvidenceLength);
        b.Property(x => x.Source).HasMaxLength(80).IsRequired();
        b.Property(x => x.ChangedByUserId);
        b.Property(x => x.OccurredAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasOne<Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ContactId, x.OccurredAt })
            .HasDatabaseName("IX_CommunicationPreferenceChanges_Contact_OccurredAt");
    }
}
