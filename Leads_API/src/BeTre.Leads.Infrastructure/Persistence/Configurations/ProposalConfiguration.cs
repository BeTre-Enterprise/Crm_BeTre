using BeTre.Leads.Domain.Proposals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> b)
    {
        b.ToTable("Proposals", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OpportunityId).IsRequired();
        b.Property(x => x.Version).IsRequired();

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.RejectedReason).HasMaxLength(1000);
        b.Property(x => x.Notes).HasMaxLength(4000);
        b.Property(x => x.TotalCost).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("BRL").IsRequired();
        b.Property(x => x.MarkupPercent).HasColumnType("decimal(9,4)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.GrossPrice).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.DiscountAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.DiscountDescription).HasMaxLength(500);
        b.Property(x => x.AdjustmentAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.AdjustmentDescription).HasMaxLength(500);
        b.Property(x => x.ShowItemUnitPrices).HasDefaultValue(true);
        b.Property(x => x.ShowItemTotals).HasDefaultValue(true);
        b.Property(x => x.ShowMarkup).HasDefaultValue(false);
        b.Property(x => x.ShowInternalCosts).HasDefaultValue(false);
        b.Property(x => x.ReturnedToDraftAt);
        b.Property(x => x.ReturnToDraftReason).HasMaxLength(1000);

        b.Property(x => x.DerivedFromProposalId);
        b.Property(x => x.RevisionReason).HasMaxLength(1000);

        b.HasIndex(x => x.DerivedFromProposalId)
            .HasDatabaseName("IX_Proposals_DerivedFromProposalId")
            .HasFilter("\"DerivedFromProposalId\" IS NOT NULL");
        b.Property(x => x.FinalPrice).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsRequired();
        b.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);

        b.Property(x => x.DeleteReason).HasMaxLength(1000);
        b.Property(x => x.CancelledAt);
        b.Property(x => x.CancelReason).HasMaxLength(1000);
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasQueryFilter(x => !x.IsDeleted);

        b.HasIndex(x => x.OpportunityId)
            .HasDatabaseName("IX_Proposals_OpportunityId");

        b.HasIndex(x => x.Status)
            .HasDatabaseName("IX_Proposals_Status");

        b.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Proposals_IsDeleted");

        b.HasIndex(x => new { x.OpportunityId, x.Version })
            .IsUnique()
            .HasDatabaseName("UX_Proposals_OpportunityId_Version");

        b.HasOne<BeTre.Leads.Domain.Opportunities.Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Sections)
            .WithOne()
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
