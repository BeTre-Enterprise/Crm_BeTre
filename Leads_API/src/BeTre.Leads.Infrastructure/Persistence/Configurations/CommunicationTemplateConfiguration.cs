using BeTre.Leads.Domain.Communication.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommunicationTemplateConfiguration
    : IEntityTypeConfiguration<CommunicationTemplate>
{
    public void Configure(EntityTypeBuilder<CommunicationTemplate> b)
    {
        b.ToTable("CommunicationTemplates", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Code).HasMaxLength(CommunicationTemplate.MaxCodeLength).IsRequired();
        b.Property(x => x.Name).HasMaxLength(CommunicationTemplate.MaxNameLength).IsRequired();

        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40).IsRequired();
        b.Property(x => x.IsActive);
        b.Property(x => x.CurrentRevisionNumber);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.UpdatedAt);
        b.Property(x => x.CreatedByUserId);
        b.Property(x => x.UpdatedByUserId);

        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_CommunicationTemplates_Code");

        b.HasIndex(x => new { x.Channel, x.IsActive })
            .HasDatabaseName("IX_CommunicationTemplates_Channel_IsActive");

        b.HasMany(x => x.Revisions)
            .WithOne()
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Metadata.FindNavigation(nameof(CommunicationTemplate.Revisions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
