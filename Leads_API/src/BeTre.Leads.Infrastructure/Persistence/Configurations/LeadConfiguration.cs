using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Shared.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DomainEmail = BeTre.Leads.Domain.Shared.ValueObjects.Email;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    public void Configure(EntityTypeBuilder<Lead> b)
    {
        b.ToTable("Leads", "dbo");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        b.Property(x => x.Email)
            .HasConversion(
                email => email.Value,
                value => DomainEmail.Create(value))
            .HasMaxLength(254)
            .IsRequired();

        b.Property(x => x.Message)
            .HasMaxLength(2000)
            .IsRequired();

        b.OwnsOne(x => x.Consent, cb =>
        {
            cb.Property(c => c.Accepted)
                .HasColumnName("ConsentAccepted")
                .IsRequired();

            cb.Property(c => c.Version)
                .HasColumnName("ConsentVersion")
                .HasMaxLength(20);

            cb.Property(c => c.Timestamp)
                .HasColumnName("ConsentTimestamp");
        });

        b.Property(x => x.Phone).HasMaxLength(40);
        b.Property(x => x.Company).HasMaxLength(120);
        b.Property(x => x.Subject).HasMaxLength(120);
        b.Property(x => x.Service).HasMaxLength(120);
        b.Property(x => x.Source).HasMaxLength(60);
        b.Property(x => x.Lang).HasMaxLength(10);

        b.Property(x => x.UtmSource).HasMaxLength(120);
        b.Property(x => x.UtmMedium).HasMaxLength(120);
        b.Property(x => x.UtmCampaign).HasMaxLength(120);
        b.Property(x => x.UtmTerm).HasMaxLength(120);
        b.Property(x => x.UtmContent).HasMaxLength(120);

        b.Property(x => x.PagePath).HasMaxLength(300);
        b.Property(x => x.PageReferrer).HasMaxLength(500);

        b.Property(x => x.ClientIp).HasMaxLength(64);
        b.Property(x => x.ClientUserAgent).HasMaxLength(500);

        b.Property(x => x.CaptchaProvider).HasMaxLength(30);
        b.Property(x => x.CaptchaScore).HasColumnType("decimal(5,2)");
        b.Property(x => x.SpamScore).HasColumnType("decimal(5,2)");

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(LeadStatus.Created);

        b.Property(x => x.DiscardReason);

        b.Property(x => x.Priority);

        b.Property(x => x.Score).HasDefaultValue(0);
        b.Property(x => x.ScoreVersion).HasDefaultValue(0);
        b.Property(x => x.ScoreUpdatedAt);

        b.HasIndex(x => new { x.Priority, x.Score, x.CreatedAt })
            .HasDatabaseName("IX_Leads_Priority_Score_CreatedAt");

        b.Property(x => x.OwnerUserId);
        b.Property(x => x.QualifiedAt);
        b.Property(x => x.QualifiedByUserId);
        b.Property(x => x.ConvertedCompanyId);
        b.Property(x => x.ConvertedContactId);
        b.Property(x => x.ConvertedOpportunityId);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);

        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.RowVersion).MapRowVersion();

        b.Property(x => x.NormalizedEmail).HasMaxLength(254);
        b.Property(x => x.NormalizedPhone).HasMaxLength(30);
        b.Property(x => x.NormalizedName).HasMaxLength(200);
        b.Property(x => x.NormalizedCompany).HasMaxLength(200);

        b.HasIndex(x => x.NormalizedEmail).HasDatabaseName("IX_Leads_NormalizedEmail");
        b.HasIndex(x => x.NormalizedPhone).HasDatabaseName("IX_Leads_NormalizedPhone");
        b.HasIndex(x => new { x.NormalizedName, x.NormalizedCompany }).HasDatabaseName("IX_Leads_NormalizedName_NormalizedCompany");

        b.HasIndex(x => new { x.Email, x.CreatedAt })
            .HasDatabaseName("IX_Leads_Email_CreatedAt");

        b.HasIndex(x => new { x.OwnerUserId, x.CreatedAt })
            .HasDatabaseName("IX_Leads_OwnerUserId_CreatedAt");

        b.HasIndex(x => new { x.CreatedAt, x.IsDeleted })
            .HasDatabaseName("IX_Leads_CreatedAt_IsDeleted");

        b.Property(x => x.SourceId);

        b.HasIndex(x => new { x.SourceId, x.CreatedAt })
            .HasDatabaseName("IX_Leads_SourceId_CreatedAt");

        b.HasOne<BeTre.Leads.Domain.CommercialSources.CommercialSource>()
            .WithMany()
            .HasForeignKey(x => x.SourceId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Property(x => x.DisqualificationReasonId);

        b.HasIndex(x => new { x.DisqualificationReasonId, x.CreatedAt })
            .HasDatabaseName("IX_Leads_DisqualificationReasonId_CreatedAt");

        b.HasOne<BeTre.Leads.Domain.CommercialReasons.LeadDisqualificationReason>()
            .WithMany()
            .HasForeignKey(x => x.DisqualificationReasonId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.QualifiedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.ConvertedCompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.ConvertedContactId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne<BeTre.Leads.Domain.Opportunities.Opportunity>()
            .WithMany()
            .HasForeignKey(x => x.ConvertedOpportunityId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
