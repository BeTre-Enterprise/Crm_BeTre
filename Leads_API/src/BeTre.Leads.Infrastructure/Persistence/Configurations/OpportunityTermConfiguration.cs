using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Terms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityTermConfiguration : IEntityTypeConfiguration<OpportunityTerm>
{
    public void Configure(EntityTypeBuilder<OpportunityTerm> b)
    {
        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            value => value,
            value => value.HasValue
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                : value);
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        b.ToTable("OpportunityTerms", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.Label).HasMaxLength(120).IsRequired();

        b.Property(x => x.Nature)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        b.Property(x => x.Currency).HasMaxLength(3);

        b.Property(x => x.Frequency)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.Counterpart)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.Description).HasMaxLength(400);
        b.Property(x => x.IsIndefinite).HasDefaultValue(false);
        b.Property(x => x.SortOrder).HasDefaultValue(0);

        b.Property(x => x.UpdatedAt).HasConversion(nullableUtcConverter);
        b.Property(x => x.CreatedAt)
            .HasConversion(utcConverter)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasIndex(x => new { x.OpportunityId, x.SortOrder })
            .HasDatabaseName("IX_OpportunityTerms_OpportunityId_SortOrder");

        b.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
