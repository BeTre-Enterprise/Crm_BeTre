using BeTre.Leads.Domain.CommercialReasons;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityLossReasonConfiguration : IEntityTypeConfiguration<OpportunityLossReason>
{
    public void Configure(EntityTypeBuilder<OpportunityLossReason> b)
    {
        b.ToTable("OpportunityLossReasons", "crm");
        ConfigureReason(b);

        var createdAt = new DateTime(2026, 8, 27, 0, 0, 0, DateTimeKind.Utc);

        b.HasData(CommercialReasonSeeds.Loss.Select(seed => new
        {
            Id = CommercialReasonSeeds.IdFor(CommercialReasonSeeds.LossCatalog, seed.Code),
            seed.Code,
            seed.Name,
            seed.Description,
            seed.SortOrder,
            IsActive = true,
            CreatedAt = createdAt,
            UpdatedAt = (DateTime?)null
        }));
    }

    internal static void ConfigureReason<T>(EntityTypeBuilder<T> b) where T : CommercialReason
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(60).IsRequired();
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.Name).IsUnique();
        b.HasIndex(x => new { x.IsActive, x.SortOrder });
    }
}

internal sealed class LeadDisqualificationReasonConfiguration : IEntityTypeConfiguration<LeadDisqualificationReason>
{
    public void Configure(EntityTypeBuilder<LeadDisqualificationReason> b)
    {
        b.ToTable("LeadDisqualificationReasons", "crm");
        OpportunityLossReasonConfiguration.ConfigureReason(b);

        var createdAt = new DateTime(2026, 8, 27, 0, 0, 0, DateTimeKind.Utc);

        b.HasData(CommercialReasonSeeds.Disqualification.Select(seed => new
        {
            Id = CommercialReasonSeeds.IdFor(CommercialReasonSeeds.DisqualificationCatalog, seed.Code),
            seed.Code,
            seed.Name,
            seed.Description,
            seed.SortOrder,
            IsActive = true,
            CreatedAt = createdAt,
            UpdatedAt = (DateTime?)null
        }));
    }
}
