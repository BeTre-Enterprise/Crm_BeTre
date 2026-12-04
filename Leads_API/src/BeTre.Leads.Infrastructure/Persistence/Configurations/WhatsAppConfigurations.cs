using BeTre.Leads.Domain.WhatsApp;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class WhatsAppConversationConfiguration : IEntityTypeConfiguration<WhatsAppConversation>
{
    public void Configure(EntityTypeBuilder<WhatsAppConversation> b)
    {
        b.ToTable("WhatsAppConversations", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Phone).HasMaxLength(WhatsAppConversation.MaxPhoneLength).IsRequired();
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.Property(x => x.Name).HasMaxLength(WhatsAppConversation.MaxNameLength);
        b.Property(x => x.Company).HasMaxLength(WhatsAppConversation.MaxCompanyLength);
        b.Property(x => x.Email).HasMaxLength(WhatsAppConversation.MaxEmailLength);
        b.Property(x => x.Need).HasMaxLength(WhatsAppConversation.MaxNeedLength);

        b.Property(x => x.ConsentVersion).HasMaxLength(WhatsAppConversation.MaxConsentVersionLength);
        b.Property(x => x.ConsentAcceptedAt);

        b.Property(x => x.LeadId);

        b.Property(x => x.Topic).HasMaxLength(WhatsAppTopic.MaxLength);
        b.Property(x => x.LastInboundAt);
        b.Property(x => x.LastAcknowledgedAt);
        b.Property(x => x.OptedOutAt);

        b.Property(x => x.CreatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.Phone)
            .IsUnique()
            .HasDatabaseName("UX_WhatsAppConversations_Phone");

        b.HasIndex(x => x.LeadId)
            .HasDatabaseName("IX_WhatsAppConversations_LeadId");
    }
}

internal sealed class WhatsAppProcessedMessageConfiguration : IEntityTypeConfiguration<WhatsAppProcessedMessage>
{
    public void Configure(EntityTypeBuilder<WhatsAppProcessedMessage> b)
    {
        b.ToTable("WhatsAppProcessedMessages", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.ExternalId).HasMaxLength(WhatsAppProcessedMessage.MaxExternalIdLength).IsRequired();
        b.Property(x => x.ProcessedAt).HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.HasIndex(x => x.ExternalId)
            .IsUnique()
            .HasDatabaseName("UX_WhatsAppProcessedMessages_ExternalId");
    }
}
