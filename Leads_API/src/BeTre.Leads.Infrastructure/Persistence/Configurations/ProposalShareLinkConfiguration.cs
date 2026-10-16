using BeTre.Leads.Domain.Proposals.Sharing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class ProposalShareLinkConfiguration : IEntityTypeConfiguration<ProposalShareLink>
{
    public void Configure(EntityTypeBuilder<ProposalShareLink> b)
    {
        b.ToTable("ProposalShareLinks", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.ProposalId).IsRequired();

        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();

        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.ExpiresAt).IsRequired();
        b.Property(x => x.RevokedReason).HasMaxLength(500);
        b.Property(x => x.ViewCount).HasDefaultValue(0).IsRequired();

        b.Property(x => x.Decision)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.DecidedByName).HasMaxLength(200);
        b.Property(x => x.DecidedByEmail).HasMaxLength(320);
        b.Property(x => x.DecisionComment).HasMaxLength(2000);

        b.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("UX_ProposalShareLinks_TokenHash");

        b.HasIndex(x => x.ProposalId)
            .HasDatabaseName("IX_ProposalShareLinks_ProposalId");

        b.HasOne<Domain.Proposals.Proposal>()
            .WithMany()
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
