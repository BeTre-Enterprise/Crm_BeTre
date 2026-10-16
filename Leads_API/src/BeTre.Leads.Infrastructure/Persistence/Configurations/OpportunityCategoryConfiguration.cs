using BeTre.Leads.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityCategoryConfiguration : IEntityTypeConfiguration<OpportunityCategory>
{
    public static readonly Guid ApplicationId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid PowerBiId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid DevelopmentId = Guid.Parse("20000000-0000-0000-0000-000000000003");

    public void Configure(EntityTypeBuilder<OpportunityCategory> b)
    {
        b.ToTable("OpportunityCategories", "crm");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.HasIndex(x => x.Name).IsUnique();
        b.HasIndex(x => x.IsActive);

        var createdAt = new DateTime(2026, 6, 9, 0, 0, 0, DateTimeKind.Utc);
        b.HasData(
            new { Id = ApplicationId, Name = "Aplicativo", Description = "Aplicativos web, mobile e soluções digitais.", IsActive = true, CreatedAt = createdAt, UpdatedAt = (DateTime?)null },
            new { Id = PowerBiId, Name = "Power BI", Description = "Dashboards, indicadores e inteligência de dados.", IsActive = true, CreatedAt = createdAt, UpdatedAt = (DateTime?)null },
            new { Id = DevelopmentId, Name = "Desenvolvimento", Description = "Desenvolvimento de software e integrações sob medida.", IsActive = true, CreatedAt = createdAt, UpdatedAt = (DateTime?)null });
    }
}
