using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities;

public sealed class Opportunity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = default!;
    public Guid CompanyId { get; private set; }
    public Guid? PrimaryContactId { get; private set; }
    public Guid? OwnerUserId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Guid StageId { get; private set; }
    public OpportunityStatus Status { get; private set; } = OpportunityStatus.Open;
    public decimal? ExpectedValue { get; private set; }
    public OpportunityRevenueRecurrence RevenueRecurrence { get; private set; } = OpportunityRevenueRecurrence.OneTime;
    public decimal? Probability { get; private set; }
    public DateTime? ExpectedCloseDate { get; private set; }

    public DateTime? EnteredCurrentStageAt { get; private set; }
    public DateTime? WonAt { get; private set; }
    public DateTime? LostAt { get; private set; }

    public string? LostReason { get; private set; }

    public Guid? LossReasonId { get; private set; }

    public Guid? SourceId { get; private set; }

    public Guid? ConvertedFromLeadId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Opportunity() { }

    public void RegisterOrigin(Guid? sourceId, Guid? convertedFromLeadId)
    {
        if (ConvertedFromLeadId is not null)
            throw new DomainException("A procedência desta oportunidade já foi registrada.");

        SourceId = sourceId;
        ConvertedFromLeadId = convertedFromLeadId;
    }

    public void AssignSource(Guid? sourceId)
    {
        if (SourceId == sourceId)
            return;

        SourceId = sourceId;
        UpdatedAt = DateTime.UtcNow;
    }

    public static Opportunity Create(
        string title,
        Guid companyId,
        Guid? primaryContactId,
        Guid? ownerUserId,
        Guid stageId,
        decimal? expectedValue,
        decimal? probability,
        DateTime? expectedCloseDate) =>
        Create(
            title,
            companyId,
            primaryContactId,
            ownerUserId,
            categoryId: null,
            stageId,
            expectedValue,
            OpportunityRevenueRecurrence.OneTime,
            probability,
            expectedCloseDate);

    public static Opportunity Create(
        string title,
        Guid companyId,
        Guid? primaryContactId,
        Guid? ownerUserId,
        Guid? categoryId,
        Guid stageId,
        decimal? expectedValue,
        OpportunityRevenueRecurrence revenueRecurrence,
        decimal? probability,
        DateTime? expectedCloseDate)
    {
        var opportunity = new Opportunity
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            Status = OpportunityStatus.Open
        };

        opportunity.ApplyData(title, companyId, primaryContactId, ownerUserId, categoryId, stageId, expectedValue, revenueRecurrence, probability, expectedCloseDate);
        opportunity.EnteredCurrentStageAt = opportunity.CreatedAt;
        return opportunity;
    }

    public void Update(
        string title,
        Guid companyId,
        Guid? primaryContactId,
        Guid? ownerUserId,
        Guid? categoryId,
        Guid stageId,
        decimal? expectedValue,
        OpportunityRevenueRecurrence revenueRecurrence,
        decimal? probability,
        DateTime? expectedCloseDate)
    {
        if (Status != OpportunityStatus.Open)
            throw new DomainException("Somente oportunidades abertas podem ser atualizadas.");

        ApplyData(title, companyId, primaryContactId, ownerUserId, categoryId, stageId, expectedValue, revenueRecurrence, probability, expectedCloseDate);
        Touch();
    }

    public void MoveStage(Guid stageId)
    {
        EnsureOpen();

        if (stageId == Guid.Empty)
            throw new DomainException("StageId é obrigatório.");

        if (StageId == stageId)
            throw new DomainException("A oportunidade já está neste estágio.");

        StageId = stageId;

        EnteredCurrentStageAt = DateTime.UtcNow;
        Touch();
    }

    public void MarkWon(decimal? expectedValue = null)
    {
        EnsureOpen();

        if (expectedValue is not null && expectedValue < 0)
            throw new DomainException("ExpectedValue inválido.");

        Status = OpportunityStatus.Won;
        WonAt = DateTime.UtcNow;
        LostAt = null;
        LossReasonId = null;
        LostReason = null;

        if (expectedValue is not null)
            ExpectedValue = expectedValue;

        Touch();
    }

    public void MarkLost(Guid lossReasonId, string? lostReason)
    {
        EnsureOpen();

        if (lossReasonId == Guid.Empty)
            throw new DomainException("Motivo da perda e obrigatorio.");

        Status = OpportunityStatus.Lost;
        LostAt = DateTime.UtcNow;
        WonAt = null;
        LossReasonId = lossReasonId;
        LostReason = string.IsNullOrWhiteSpace(lostReason) ? null : lostReason.Trim();
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public void Reopen()
    {
        if (Status == OpportunityStatus.Open)
            return;

        Status = OpportunityStatus.Open;
        WonAt = null;
        LostAt = null;
        LossReasonId = null;
        LostReason = null;

        EnteredCurrentStageAt = DateTime.UtcNow;
        Touch();
    }

    public void ReassignCompany(Guid companyId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("CompanyId é obrigatório.");

        if (CompanyId == companyId)
            return;

        CompanyId = companyId;
        Touch();
    }

    public void ReassignPrimaryContact(Guid contactId)
    {
        if (contactId == Guid.Empty)
            throw new DomainException("PrimaryContactId inválido.");

        if (PrimaryContactId == contactId)
            return;

        PrimaryContactId = contactId;
        Touch();
    }

    public void ClearPrimaryContact()
    {
        if (PrimaryContactId is null)
            return;

        PrimaryContactId = null;
        Touch();
    }

    private void ApplyData(
        string title,
        Guid companyId,
        Guid? primaryContactId,
        Guid? ownerUserId,
        Guid? categoryId,
        Guid stageId,
        decimal? expectedValue,
        OpportunityRevenueRecurrence revenueRecurrence,
        decimal? probability,
        DateTime? expectedCloseDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title é obrigatório.");

        if (companyId == Guid.Empty)
            throw new DomainException("CompanyId é obrigatório.");

        if (stageId == Guid.Empty)
            throw new DomainException("StageId é obrigatório.");

        if (primaryContactId == Guid.Empty)
            throw new DomainException("PrimaryContactId inválido.");

        if (ownerUserId == Guid.Empty)
            throw new DomainException("OwnerUserId inválido.");

        if (expectedValue is not null && expectedValue < 0)
            throw new DomainException("ExpectedValue inválido.");

        if (probability is < 0 or > 1)
            throw new DomainException("Probability deve estar entre 0 e 1.");

        if (StageId != Guid.Empty && StageId != stageId)
            EnteredCurrentStageAt = DateTime.UtcNow;

        Title = title.Trim();
        CompanyId = companyId;
        PrimaryContactId = primaryContactId;
        OwnerUserId = ownerUserId;
        CategoryId = categoryId;
        StageId = stageId;
        ExpectedValue = expectedValue;
        RevenueRecurrence = revenueRecurrence;
        Probability = probability;
        ExpectedCloseDate = expectedCloseDate;
    }

    private void EnsureOpen()
    {
        if (Status != OpportunityStatus.Open)
            throw new DomainException("Ação permitida somente para oportunidades abertas.");
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
