using BeTre.Leads.Domain.CommercialRecords;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class AttachmentMetadataConfiguration : IEntityTypeConfiguration<AttachmentMetadata>
{
    public void Configure(EntityTypeBuilder<AttachmentMetadata> b)
    {
        b.ToTable("AttachmentMetadata", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.EntityType)
            .HasMaxLength(60)
            .IsRequired();

        b.Property(x => x.FileName)
            .HasMaxLength(260)
            .IsRequired();

        b.Property(x => x.ContentType)
            .HasMaxLength(120)
            .IsRequired();

        b.Property(x => x.StorageKey)
            .HasMaxLength(500);

        b.Property(x => x.Checksum)
            .HasMaxLength(64);

        b.Property(x => x.ExternalReference)
            .HasMaxLength(1000);

        b.Property(x => x.Notes)
            .HasMaxLength(1000);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt })
            .HasDatabaseName("IX_AttachmentMetadata_Entity_CreatedAt");

        b.HasIndex(x => x.UploadedByUserId)
            .HasDatabaseName("IX_AttachmentMetadata_UploadedByUserId");

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
