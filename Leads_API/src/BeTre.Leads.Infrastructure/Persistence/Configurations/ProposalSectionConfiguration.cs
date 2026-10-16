using BeTre.Leads.Domain.Proposals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ProposalSectionConfiguration : IEntityTypeConfiguration<ProposalSection>
{
    public void Configure(EntityTypeBuilder<ProposalSection> b)
    {
        b.ToTable("ProposalSections", "crm");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProposalId).IsRequired();
        b.Property(x => x.Title).HasMaxLength(160).IsRequired();
        b.Property(x => x.Content).HasMaxLength(8000).IsRequired();
        b.Property(x => x.Type).HasMaxLength(20).HasDefaultValue("Text").IsRequired();
        b.Property(x => x.SortOrder).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => new { x.ProposalId, x.SortOrder })
            .IsUnique()
            .HasDatabaseName("UX_ProposalSections_ProposalId_SortOrder");
    }
}
