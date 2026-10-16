using BeTre.Leads.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal sealed class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> b)
    {
        b.ToTable("Opportunities", "crm");

        b.HasKey(x => x.Id);

        b.Property(x => x.Title)
            .HasMaxLength(180)
            .IsRequired();

        b.Property(x => x.CompanyId).IsRequired();
        b.Property(x => x.StageId).IsRequired();

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        b.Property(x => x.ExpectedValue).HasColumnType("decimal(18,2)");

        b.Property(x => x.EnteredCurrentStageAt);
        b.Property(x => x.RevenueRecurrence)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(OpportunityRevenueRecurrence.OneTime);
        b.Property(x => x.Probability).HasColumnType("decimal(5,4)");
        b.Property(x => x.LostReason).HasMaxLength(500);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("(now() AT TIME ZONE 'utc')");

        b.Property(x => x.UpdatedAt);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedAt);
        b.Property(x => x.RowVersion).MapRowVersion();

        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.LossReasonId);

        b.HasIndex(x => new { x.LossReasonId, x.LostAt })
            .HasDatabaseName("IX_Opportunities_LossReasonId_LostAt");

        b.HasOne<BeTre.Leads.Domain.CommercialReasons.OpportunityLossReason>()
            .WithMany()
            .HasForeignKey(x => x.LossReasonId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Property(x => x.SourceId);
        b.Property(x => x.ConvertedFromLeadId);

        b.HasIndex(x => new { x.SourceId, x.CreatedAt })
            .HasDatabaseName("IX_Opportunities_SourceId_CreatedAt");

        b.HasOne<BeTre.Leads.Domain.CommercialSources.CommercialSource>()
            .WithMany()
            .HasForeignKey(x => x.SourceId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.ConvertedFromLeadId)
            .HasDatabaseName("IX_Opportunities_ConvertedFromLeadId");

        b.HasIndex(x => x.StageId)
            .HasDatabaseName("IX_Opportunities_StageId");

        b.HasIndex(x => x.Status)
            .HasDatabaseName("IX_Opportunities_Status");

        b.HasIndex(x => x.CompanyId)
            .HasDatabaseName("IX_Opportunities_CompanyId");

        b.HasIndex(x => x.OwnerUserId)
            .HasDatabaseName("IX_Opportunities_OwnerUserId");
        b.HasIndex(x => x.CategoryId).HasDatabaseName("IX_Opportunities_CategoryId");

        b.HasIndex(x => x.IsDeleted)
            .HasDatabaseName("IX_Opportunities_IsDeleted");

        b.HasIndex(x => new { x.Status, x.StageId, x.CreatedAt })
            .HasDatabaseName("IX_Opportunities_Status_StageId_CreatedAt");

        b.HasIndex(x => new { x.Status, x.StageId, x.EnteredCurrentStageAt })
            .HasDatabaseName("IX_Opportunities_Status_StageId_EnteredCurrentStageAt");

        b.HasIndex(x => new { x.Status, x.OwnerUserId })
            .HasDatabaseName("IX_Opportunities_Status_OwnerUserId");

        b.HasIndex(x => new { x.Status, x.ExpectedCloseDate })
            .HasDatabaseName("IX_Opportunities_Status_ExpectedCloseDate");

        b.HasOne<BeTre.Leads.Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.Contacts.Contact>()
            .WithMany()
            .HasForeignKey(x => x.PrimaryContactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<BeTre.Leads.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne<OpportunityStage>()
            .WithMany()
            .HasForeignKey(x => x.StageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<OpportunityCategory>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
