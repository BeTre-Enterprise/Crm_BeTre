using BeTre.Leads.Domain.Contacts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> b)
    {
        b.ToTable("Contacts", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.CompanyId).IsRequired();

        b.Property(x => x.Name)
            .HasMaxLength(160)
            .IsRequired();

        b.Property(x => x.Email).HasMaxLength(254);
        b.Property(x => x.AdditionalEmailsJson).HasColumnType("text");
        b.Property(x => x.Phone).HasMaxLength(40);
        b.Property(x => x.WhatsApp).HasMaxLength(40);
        b.Property(x => x.Title).HasMaxLength(120);
        b.Property(x => x.Notes).HasMaxLength(2000);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsPrimary).HasDefaultValue(false);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.NormalizedName).HasMaxLength(200);
        b.Property(x => x.NormalizedEmail).HasMaxLength(254);
        b.Property(x => x.NormalizedPhone).HasMaxLength(30);
        b.Property(x => x.NormalizedWhatsApp).HasMaxLength(30);

        b.HasIndex(x => new { x.CompanyId, x.NormalizedEmail }).HasDatabaseName("IX_Contacts_CompanyId_NormalizedEmail");
        b.HasIndex(x => new { x.CompanyId, x.NormalizedPhone }).HasDatabaseName("IX_Contacts_CompanyId_NormalizedPhone");
        b.HasIndex(x => x.NormalizedEmail).HasDatabaseName("IX_Contacts_NormalizedEmail");

        b.HasIndex(x => x.CompanyId)
            .HasDatabaseName("IX_Contacts_CompanyId");

        b.HasIndex(x => x.OwnerUserId)
            .HasDatabaseName("IX_Contacts_OwnerUserId");

        b.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Contacts_IsDeleted");

        b.HasIndex(x => new { x.CompanyId, x.Email })
            .IsUnique()
            .HasFilter("\"Email\" IS NOT NULL AND \"IsDeleted\" = false")
            .HasDatabaseName("UX_Contacts_CompanyId_Email");

        b.HasOne<BeTre.Leads.Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
