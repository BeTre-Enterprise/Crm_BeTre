using BeTre.Leads.Domain.RateCard;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class RateCardRateConfiguration : IEntityTypeConfiguration<RateCardRate>
{
    public void Configure(EntityTypeBuilder<RateCardRate> b)
    {
        b.ToTable("RateCardRates", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.HourlyRate)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        b.Property(x => x.Currency)
            .HasMaxLength(3)
            .HasDefaultValue("BRL")
            .IsRequired();

        b.Property(x => x.ValidFrom).IsRequired();
        b.Property(x => x.ValidTo);
        b.Property(x => x.Notes).HasMaxLength(2000);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.LaborRoleId)
            .HasDatabaseName("IX_RateCardRates_LaborRoleId");

        b.HasIndex(x => new { x.LaborRoleId, x.ValidFrom, x.ValidTo })
            .HasDatabaseName("IX_RateCardRates_LaborRole_Validity");

        b.HasIndex(x => new { x.Currency, x.ValidFrom })
            .HasDatabaseName("IX_RateCardRates_Currency_ValidFrom");

        b.HasIndex(x => new { x.LaborRoleId, x.Currency })
            .IsUnique()
            .HasFilter("\"ValidTo\" IS NULL")
            .HasDatabaseName("UX_RateCardRates_OpenPeriod");

        b.HasIndex(x => new { x.LaborRoleId, x.Currency, x.ValidFrom })
            .IsUnique()
            .HasDatabaseName("UX_RateCardRates_Start");

        b.HasOne<LaborRole>()
            .WithMany()
            .HasForeignKey(x => x.LaborRoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
