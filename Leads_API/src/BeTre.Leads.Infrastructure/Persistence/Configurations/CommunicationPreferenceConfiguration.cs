using BeTre.Leads.Domain.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommunicationPreferenceConfiguration
    : IEntityTypeConfiguration<CommunicationPreference>
{
    public void Configure(EntityTypeBuilder<CommunicationPreference> b)
    {
        b.ToTable("CommunicationPreferences", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.ContactId).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.LegalBasis).HasMaxLength(CommunicationPreference.MaxLegalBasisLength);
        b.Property(x => x.Evidence).HasMaxLength(CommunicationPreference.MaxEvidenceLength);
        b.Property(x => x.RecordedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.ChangedAt);
        b.Property(x => x.ChangedByUserId);

        b.HasOne<Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ContactId, x.Channel, x.Purpose })
            .IsUnique()
            .HasDatabaseName("UX_CommunicationPreferences_Contact_Channel_Purpose");
    }
}
