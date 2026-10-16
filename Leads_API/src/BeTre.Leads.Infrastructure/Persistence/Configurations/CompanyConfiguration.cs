using BeTre.Leads.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.ToTable("Companies", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(160)
            .IsRequired();

        b.Property(x => x.TradeName).HasMaxLength(160);
        b.Property(x => x.Cnpj).HasMaxLength(14);
        b.Property(x => x.Website).HasMaxLength(300);
        b.Property(x => x.Industry).HasMaxLength(120);
        b.Property(x => x.SizeRange).HasMaxLength(60);
        b.Property(x => x.Notes).HasMaxLength(2000);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsArchived).HasDefaultValue(false);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.NormalizedName).HasMaxLength(200);
        b.Property(x => x.NormalizedTradeName).HasMaxLength(200);
        b.Property(x => x.NormalizedDomain).HasMaxLength(255);

        b.HasIndex(x => x.NormalizedName).HasDatabaseName("IX_Companies_NormalizedName");
        b.HasIndex(x => x.NormalizedTradeName).HasDatabaseName("IX_Companies_NormalizedTradeName");
        b.HasIndex(x => x.NormalizedDomain).HasDatabaseName("IX_Companies_NormalizedDomain");

        b.HasIndex(x => x.Name)
            .HasDatabaseName("IX_Companies_Name");

        b.HasIndex(x => x.OwnerUserId)
            .HasDatabaseName("IX_Companies_OwnerUserId");

        b.HasIndex(x => x.IsArchived)
            .HasDatabaseName("IX_Companies_IsArchived");

        b.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Companies_IsDeleted");

        b.HasIndex(x => x.Cnpj)
            .IsUnique()
            .HasFilter("\"Cnpj\" IS NOT NULL AND \"IsDeleted\" = false")
            .HasDatabaseName("UX_Companies_Cnpj");

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
