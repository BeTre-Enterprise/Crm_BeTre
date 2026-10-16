using BeTre.Leads.Domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.OccurredAt)
            .IsRequired();

        b.Property(x => x.ActorEmail)
            .HasMaxLength(254);

        b.Property(x => x.Action)
            .HasMaxLength(80)
            .IsRequired();

        b.Property(x => x.EntityType)
            .HasMaxLength(120)
            .IsRequired();

        b.Property(x => x.EntityId)
            .HasMaxLength(120);

        b.Property(x => x.RequestId)
            .HasMaxLength(100)
            .IsRequired();

        b.Property(x => x.TraceId)
            .HasMaxLength(120)
            .IsRequired();

        b.Property(x => x.Ip)
            .HasMaxLength(64);

        b.Property(x => x.UserAgent)
            .HasMaxLength(500);

        b.Property(x => x.OldValuesJson)
            .HasColumnType("text");

        b.Property(x => x.NewValuesJson)
            .HasColumnType("text");

        b.Property(x => x.MetadataJson)
            .HasColumnType("text");

        b.HasIndex(x => x.OccurredAt)
            .HasDatabaseName("IX_AuditLogs_OccurredAt");

        b.HasIndex(x => new { x.EntityType, x.EntityId })
            .HasDatabaseName("IX_AuditLogs_Entity");

        b.HasIndex(x => x.ActorUserId)
            .HasDatabaseName("IX_AuditLogs_ActorUserId");

        b.HasIndex(x => x.Action)
            .HasDatabaseName("IX_AuditLogs_Action");
    }
}
