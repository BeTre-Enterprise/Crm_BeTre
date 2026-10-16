using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Stakeholders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityStakeholderConfiguration : IEntityTypeConfiguration<OpportunityStakeholder>
{
    public void Configure(EntityTypeBuilder<OpportunityStakeholder> b)
    {
        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            value => value,
            value => value.HasValue
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                : value);
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        b.ToTable("OpportunityStakeholders", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.ContactId).IsRequired();

        b.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.IsPrimary).HasDefaultValue(false);
        b.Property(x => x.Notes).HasMaxLength(400);

        b.Property(x => x.UpdatedAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.CreatedAt)
            .HasConversion(utcConverter)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasIndex(x => new { x.OpportunityId, x.ContactId })
            .IsUnique()
            .HasDatabaseName("UX_OpportunityStakeholders_Opportunity_Contact");

        b.HasIndex(x => x.OpportunityId)
            .IsUnique()
            .HasFilter("\"IsPrimary\" = true")
            .HasDatabaseName("UX_OpportunityStakeholders_Primary");

        b.HasIndex(x => x.ContactId)
            .HasDatabaseName("IX_OpportunityStakeholders_ContactId");

        b.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
