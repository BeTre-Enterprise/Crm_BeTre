using BeTre.Leads.Domain.Shared.ValueObjects;

namespace BeTre.Leads.Domain.Leads;

public sealed partial class Lead
{

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; } = default!;

    public Email Email { get; private set; } = default!;

    public string Message { get; private set; } = default!;

    public ConsentInfo Consent { get; private set; } = default!;

    public string? Phone { get; private set; }

    public string? Company { get; private set; }

    public string? Subject { get; private set; }

    public string? Service { get; private set; }

    public string? Source { get; private set; }

    public Guid? SourceId { get; private set; }

    public Guid? DisqualificationReasonId { get; private set; }

    public LeadPriority Priority { get; private set; } = LeadPriority.Normal;

    public int Score { get; private set; }

    public int ScoreVersion { get; private set; }

    public DateTime? ScoreUpdatedAt { get; private set; }

    public string? Lang { get; private set; }

    public string? UtmSource { get; private set; }

    public string? UtmMedium { get; private set; }

    public string? UtmCampaign { get; private set; }

    public string? UtmTerm { get; private set; }

    public string? UtmContent { get; private set; }

    public string? PagePath { get; private set; }

    public string? PageReferrer { get; private set; }

    public string? ClientIp { get; private set; }

    public string? ClientUserAgent { get; private set; }

    public string? CaptchaProvider { get; private set; }

    public decimal? CaptchaScore { get; private set; }

    public decimal? SpamScore { get; private set; }

    public LeadStatus Status { get; private set; } = LeadStatus.Created;

    public string? DiscardReason { get; private set; }

    public Guid? OwnerUserId { get; private set; }

    public DateTime? QualifiedAt { get; private set; }

    public Guid? QualifiedByUserId { get; private set; }

    public Guid? ConvertedCompanyId { get; private set; }

    public Guid? ConvertedContactId { get; private set; }

    public Guid? ConvertedOpportunityId { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; private set; }

    public string? NormalizedEmail { get; private set; }
    public string? NormalizedPhone { get; private set; }
    public string? NormalizedName { get; private set; }
    public string? NormalizedCompany { get; private set; }

    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public bool IsDeleted { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    private Lead() { }
}
