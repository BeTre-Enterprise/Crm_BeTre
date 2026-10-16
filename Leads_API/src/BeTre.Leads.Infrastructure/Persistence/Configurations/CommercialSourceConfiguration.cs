using BeTre.Leads.Domain.CommercialSources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommercialSourceConfiguration : IEntityTypeConfiguration<CommercialSource>
{

    public static Guid IdFor(string code)
    {
        var bytes = System.Security.Cryptography.MD5.HashData(
            System.Text.Encoding.UTF8.GetBytes($"commercial-source:{code}"));

        return new Guid(bytes);
    }

    public void Configure(EntityTypeBuilder<CommercialSource> b)
    {
        b.ToTable("CommercialSources", "crm");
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

        var createdAt = new DateTime(2026, 8, 27, 0, 0, 0, DateTimeKind.Utc);

        b.HasData(CommercialSourceSeed.All.Select(seed => new
        {
            Id = IdFor(seed.Code),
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
