using BeTre.Leads.Domain.Communication.Automation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class AutomationRuleConfiguration : IEntityTypeConfiguration<AutomationRule>
{
    public void Configure(EntityTypeBuilder<AutomationRule> b)
    {
        b.ToTable("AutomationRules", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Name).HasMaxLength(AutomationRule.MaxNameLength).IsRequired();
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(40).IsRequired();
        b.Property(x => x.TemplateId).IsRequired();
        b.Property(x => x.IsActive);
        b.Property(x => x.SendHourLocal);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.UpdatedAt);
        b.Property(x => x.CreatedByUserId);
        b.Property(x => x.UpdatedByUserId);

        b.HasOne<Domain.Communication.Templates.CommunicationTemplate>()
            .WithMany()
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.IsActive).HasDatabaseName("IX_AutomationRules_IsActive");
    }
}
