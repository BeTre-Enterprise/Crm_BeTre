using BeTre.Leads.Domain.CommercialRecords;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> b)
    {
        b.ToTable("Notes", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.EntityType)
            .HasMaxLength(60)
            .IsRequired();

        b.Property(x => x.Text)
            .HasMaxLength(4000)
            .IsRequired();

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt })
            .HasDatabaseName("IX_Notes_Entity_CreatedAt");

        b.HasIndex(x => x.CreatedByUserId)
            .HasDatabaseName("IX_Notes_CreatedByUserId");

        b.HasQueryFilter(x => !x.IsDeleted);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
