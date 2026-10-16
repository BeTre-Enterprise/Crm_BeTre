using BeTre.Leads.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notifications", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Type)
            .HasMaxLength(60)
            .IsRequired();

        b.Property(x => x.Title)
            .HasMaxLength(160)
            .IsRequired();

        b.Property(x => x.Message)
            .HasMaxLength(1000)
            .IsRequired();

        b.Property(x => x.Category)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(NotificationCategory.Assignment)
            .HasSentinel((NotificationCategory)(-1));

        b.Property(x => x.Severity)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(NotificationSeverity.Info);

        b.Property(x => x.RelatedEntityType)
            .HasMaxLength(60);

        b.Property(x => x.ActionUrl)
            .HasMaxLength(400);

        b.Property(x => x.DedupeKey)
            .HasMaxLength(200);

        b.Property(x => x.MetadataJson)
            .HasColumnType("text");

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Ignore(x => x.IsRead);
        b.Ignore(x => x.IsResolved);

        b.HasIndex(x => x.UserId).HasDatabaseName("IX_Notifications_UserId");
        b.HasIndex(x => new { x.UserId, x.ReadAt, x.CreatedAt }).HasDatabaseName("IX_Notifications_User_ReadAt_CreatedAt");

        b.HasIndex(x => new { x.UserId, x.Type, x.RelatedEntityType, x.RelatedEntityId })
            .HasDatabaseName("IX_Notifications_User_Type_Related");

        b.HasIndex(x => new { x.UserId, x.DedupeKey })
            .HasDatabaseName("UX_Notifications_User_DedupeKey")
            .IsUnique()
            .HasFilter("\"DedupeKey\" IS NOT NULL");

        b.HasIndex(x => new { x.UserId, x.ResolvedAt, x.ReadAt })
            .HasDatabaseName("IX_Notifications_User_ResolvedAt_ReadAt");

        b.HasIndex(x => x.ExpiresAt).HasDatabaseName("IX_Notifications_ExpiresAt");

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
