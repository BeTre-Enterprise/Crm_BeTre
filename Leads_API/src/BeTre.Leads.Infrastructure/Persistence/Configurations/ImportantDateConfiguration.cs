using BeTre.Leads.Domain.ImportantDates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ImportantDateConfiguration : IEntityTypeConfiguration<ImportantDate>
{
    public void Configure(EntityTypeBuilder<ImportantDate> b)
    {
        b.ToTable("ImportantDates", "crm", table =>
        {

            table.HasCheckConstraint(
                "CK_ImportantDates_OneOwner",
                "(\"ContactId\" IS NOT NULL AND \"CompanyId\" IS NULL) OR (\"ContactId\" IS NULL AND \"CompanyId\" IS NOT NULL)");

            table.HasCheckConstraint("CK_ImportantDates_Month", "\"Month\" BETWEEN 1 AND 12");
            table.HasCheckConstraint("CK_ImportantDates_Day", "\"Day\" BETWEEN 1 AND 31");
        });

        b.HasKey(x => x.Id);

        b.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        b.Property(x => x.Day).IsRequired();
        b.Property(x => x.Month).IsRequired();
        b.Property(x => x.Year);
        b.Property(x => x.Label).HasMaxLength(ImportantDate.MaxLabelLength);
        b.Property(x => x.Source).HasMaxLength(200);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedByUserId);

        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.UpdatedAt);

        b.HasOne<Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ContactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.ContactId).HasDatabaseName("IX_ImportantDates_ContactId");
        b.HasIndex(x => x.CompanyId).HasDatabaseName("IX_ImportantDates_CompanyId");

        b.HasIndex(x => new { x.Month, x.Day })
            .HasDatabaseName("IX_ImportantDates_Month_Day")
            .HasFilter("\"IsActive\" = true");
    }
}
