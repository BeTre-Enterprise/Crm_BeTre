using BeTre.Leads.Domain.CommercialAgreements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommercialAgreementConfiguration : IEntityTypeConfiguration<CommercialAgreement>
{
    public void Configure(EntityTypeBuilder<CommercialAgreement> b)
    {
        b.ToTable("CommercialAgreements", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.ProposalId).IsRequired();
        b.Property(x => x.ProposalIdentityId).IsRequired();
        b.Property(x => x.VersionNumber).IsRequired();
        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.CompanyId).IsRequired();
        b.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        b.Property(x => x.OwnerName).HasMaxLength(200);

        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("BRL").IsRequired();
        b.Property(x => x.TotalCost).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.MarkupPercent).HasColumnType("decimal(9,4)").IsRequired();
        b.Property(x => x.GrossPrice).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.DiscountDescription).HasMaxLength(500);
        b.Property(x => x.AdjustmentAmount).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.AdjustmentDescription).HasMaxLength(500);
        b.Property(x => x.FinalPrice).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.Notes).HasMaxLength(4000);
        b.Property(x => x.AcceptedAt).IsRequired();

        b.Property(x => x.AcceptanceMethod)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        b.Property(x => x.AcceptanceContext).HasMaxLength(500);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.ProposalId)
            .IsUnique()
            .HasDatabaseName("UX_CommercialAgreements_ProposalId");

        b.HasIndex(x => x.OpportunityId)
            .HasDatabaseName("IX_CommercialAgreements_OpportunityId");

        b.HasIndex(x => x.CompanyId)
            .HasDatabaseName("IX_CommercialAgreements_CompanyId");

        b.HasIndex(x => x.AcceptedAt)
            .HasDatabaseName("IX_CommercialAgreements_AcceptedAt");

        b.HasOne<Domain.Proposals.Proposal>()
            .WithMany()
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Domain.Opportunities.Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.AgreementId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Parties)
            .WithOne()
            .HasForeignKey(x => x.AgreementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CommercialAgreementItemConfiguration : IEntityTypeConfiguration<CommercialAgreementItem>
{
    public void Configure(EntityTypeBuilder<CommercialAgreementItem> b)
    {
        b.ToTable("CommercialAgreementItems", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.AgreementId).IsRequired();
        b.Property(x => x.ProposalItemId).IsRequired();
        b.Property(x => x.SortOrder).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);

        b.Property(x => x.Nature)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Quantity).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.RecurrenceFrequency)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.Consideration)
            .HasConversion<string>()
            .HasMaxLength(30);

        b.Property(x => x.ServiceCatalogCode).HasMaxLength(40);
        b.Property(x => x.ServiceCatalogName).HasMaxLength(200);

        b.HasIndex(x => new { x.AgreementId, x.SortOrder })
            .HasDatabaseName("IX_CommercialAgreementItems_Agreement_Order");
    }
}

internal sealed class CommercialAgreementPartyConfiguration : IEntityTypeConfiguration<CommercialAgreementParty>
{
    public void Configure(EntityTypeBuilder<CommercialAgreementParty> b)
    {
        b.ToTable("CommercialAgreementParties", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.AgreementId).IsRequired();
        b.Property(x => x.ContactId).IsRequired();
        b.Property(x => x.ContactName).HasMaxLength(200).IsRequired();

        b.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        b.HasIndex(x => new { x.AgreementId, x.ContactId })
            .IsUnique()
            .HasDatabaseName("UX_CommercialAgreementParties_Agreement_Contact");
    }
}
