using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.ServiceCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ProposalItemConfiguration : IEntityTypeConfiguration<ProposalItem>
{
    public void Configure(EntityTypeBuilder<ProposalItem> b)
    {
        b.ToTable("ProposalItems", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.ProposalId).IsRequired();
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Quantity).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();

        b.Property(x => x.SortOrder).HasDefaultValue(0).IsRequired();

        b.Property(x => x.Nature)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Proposals.ProposalItemNature.OneTime)
            .IsRequired();

        b.Property(x => x.RecurrenceFrequency)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.RecurrenceInterval);
        b.Property(x => x.RecurrenceStartAt);
        b.Property(x => x.RecurrenceEndAt);
        b.Property(x => x.RecurrenceCycleCount);

        b.Property(x => x.Consideration)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.ServiceCatalogCode).HasMaxLength(50);
        b.Property(x => x.ServiceCatalogName).HasMaxLength(200);

        b.HasIndex(x => new { x.ProposalId, x.SortOrder })
            .HasDatabaseName("IX_ProposalItems_Proposal_SortOrder");

        b.HasIndex(x => x.ProposalId)
            .HasDatabaseName("IX_ProposalItems_ProposalId");

        b.HasIndex(x => x.ServiceCatalogItemId)
            .HasDatabaseName("IX_ProposalItems_ServiceCatalogItemId");

        b.HasOne<ServiceCatalogItem>()
            .WithMany()
            .HasForeignKey(x => x.ServiceCatalogItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
