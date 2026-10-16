using BeTre.Leads.Domain.Communication.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class CommunicationTemplateRevisionConfiguration
    : IEntityTypeConfiguration<CommunicationTemplateRevision>
{
    public void Configure(EntityTypeBuilder<CommunicationTemplateRevision> b)
    {
        b.ToTable("CommunicationTemplateRevisions", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.TemplateId).IsRequired();
        b.Property(x => x.Number);
        b.Property(x => x.Subject).HasMaxLength(CommunicationTemplateRevision.MaxSubjectLength);
        b.Property(x => x.Body).HasMaxLength(CommunicationTemplateRevision.MaxBodyLength).IsRequired();

        b.Property(x => x.AllowedVariables).HasMaxLength(1000).IsRequired();

        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.CreatedByUserId);

        b.HasIndex(x => new { x.TemplateId, x.Number })
            .IsUnique()
            .HasDatabaseName("UX_CommunicationTemplateRevisions_Template_Number");
    }
}
