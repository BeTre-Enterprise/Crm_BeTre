using BeTre.Leads.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityStageConfiguration : IEntityTypeConfiguration<OpportunityStage>
{
    public static readonly Guid ProspectingId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid DiscoveryId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid SolutionId = Guid.Parse("10000000-0000-0000-0000-000000000003");
    public static readonly Guid ProposalId = Guid.Parse("10000000-0000-0000-0000-000000000004");
    public static readonly Guid NegotiationId = Guid.Parse("10000000-0000-0000-0000-000000000005");
    public static readonly Guid ContractingId = Guid.Parse("10000000-0000-0000-0000-000000000006");

    public void Configure(EntityTypeBuilder<OpportunityStage> b)
    {
        b.ToTable("OpportunityStages", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.AttentionDays);

        b.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);

        b.Property(x => x.IsActive).HasDefaultValue(true);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);

        b.HasIndex(x => x.SortOrder)
            .IsUnique()
            .HasDatabaseName("IX_OpportunityStages_SortOrder");

        b.HasData(
            new { Id = ProspectingId, Name = "Prospecting", Description = "Primeiro contato e validação inicial da oportunidade.", SortOrder = 1, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null },
            new { Id = DiscoveryId, Name = "Discovery", Description = "Diagnóstico de contexto, necessidade e aderência.", SortOrder = 2, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null },
            new { Id = SolutionId, Name = "Solution", Description = "Definição da solução, escopo e composição comercial.", SortOrder = 3, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null },
            new { Id = ProposalId, Name = "Proposal", Description = "Proposta comercial em preparação ou apresentada.", SortOrder = 4, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null },
            new { Id = NegotiationId, Name = "Negotiation", Description = "Negociação de valores, prazos e condições.", SortOrder = 5, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null },
            new { Id = ContractingId, Name = "Contracting", Description = "Formalização contratual e preparação do início.", SortOrder = 6, IsActive = true, CreatedAt = new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc), UpdatedAt = (DateTime?)null });
    }
}
