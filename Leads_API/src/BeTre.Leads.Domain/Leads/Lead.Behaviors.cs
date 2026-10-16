using BeTre.Leads.Domain.Deduplication;
using BeTre.Leads.Domain.Leads.Scoring;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Leads;

public sealed partial class Lead
{

    public void MarkEmailed()
    {
        LeadLifecycle.EnsureAllowed(Status, LeadStatus.Emailed);

        Status = LeadStatus.Emailed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkProcessed()
    {
        LeadLifecycle.EnsureAllowed(Status, LeadStatus.Processed);

        Status = LeadStatus.Processed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Discard(Guid disqualificationReasonId, string? reason = null)
    {
        LeadLifecycle.EnsureAllowed(Status, LeadStatus.Discarded);

        if (disqualificationReasonId == Guid.Empty)
            throw new DomainException("Motivo da desqualificacao e obrigatorio.");

        Status = LeadStatus.Discarded;
        DisqualificationReasonId = disqualificationReasonId;
        DiscardReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void AssignOwner(Guid ownerUserId)
    {
        if (ownerUserId == Guid.Empty)
            throw new DomainException("OwnerUserId inválido.");

        OwnerUserId = ownerUserId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkQualified(
        Guid qualifiedByUserId,
        Guid companyId,
        Guid contactId,
        Guid? opportunityId,
        DateTime qualifiedAtUtc)
    {

        LeadLifecycle.EnsureAllowed(Status, LeadStatus.Processed);

        if (QualifiedAt is not null ||
            ConvertedCompanyId is not null ||
            ConvertedContactId is not null ||
            ConvertedOpportunityId is not null)
        {
            throw new DomainException("Lead já qualificado.");
        }

        if (qualifiedByUserId == Guid.Empty)
            throw new DomainException("QualifiedByUserId inválido.");

        if (companyId == Guid.Empty)
            throw new DomainException("ConvertedCompanyId inválido.");

        if (contactId == Guid.Empty)
            throw new DomainException("ConvertedContactId inválido.");

        if (opportunityId == Guid.Empty)
            throw new DomainException("ConvertedOpportunityId inválido.");

        Status = LeadStatus.Processed;
        QualifiedAt = qualifiedAtUtc;
        QualifiedByUserId = qualifiedByUserId;
        ConvertedCompanyId = companyId;
        ConvertedContactId = contactId;
        ConvertedOpportunityId = opportunityId;
        UpdatedAt = qualifiedAtUtc;
    }

    public void UpdateAdminData(
        string name,
        string email,
        string message,
        bool consentAccepted,
        string? consentVersion,
        string? phone,
        string? company,
        string? subject,
        string? service,
        string? source,
        string? lang,
        string? utmSource,
        string? utmMedium,
        string? utmCampaign,
        string? utmTerm,
        string? utmContent,
        string? pagePath,
        string? pageReferrer)
    {

        if (LeadLifecycle.Terminal.Contains(Status))
            throw new DomainException(
                Status == LeadStatus.Processed
                    ? "Este lead ja foi convertido. Corrija os dados na empresa ou no contato gerados por ele."
                    : "Este lead ja foi descartado e os dados de captura nao podem mais ser reescritos.");

        var updated = Create(new LeadCreateParams(
            Name: name,
            Email: email,
            Message: message,
            ConsentAccepted: consentAccepted,
            ConsentVersion: consentVersion,
            Phone: phone,
            Company: company,
            Subject: subject,
            Service: service,
            Source: source,
            Lang: lang,
            UtmSource: utmSource,
            UtmMedium: utmMedium,
            UtmCampaign: utmCampaign,
            UtmTerm: utmTerm,
            UtmContent: utmContent,
            PagePath: pagePath,
            PageReferrer: pageReferrer,
            ClientIp: ClientIp,
            ClientUserAgent: ClientUserAgent,
            CaptchaProvider: CaptchaProvider ?? "admin-manual",
            CaptchaScore: CaptchaScore,
            SpamScore: SpamScore));

        Name = updated.Name;
        Email = updated.Email;
        Message = updated.Message;
        Consent = updated.Consent;
        Phone = updated.Phone;
        Company = updated.Company;
        Subject = updated.Subject;
        Service = updated.Service;
        Source = updated.Source;
        Lang = updated.Lang;
        UtmSource = updated.UtmSource;
        UtmMedium = updated.UtmMedium;
        UtmCampaign = updated.UtmCampaign;
        UtmTerm = updated.UtmTerm;
        UtmContent = updated.UtmContent;
        PagePath = updated.PagePath;
        PageReferrer = updated.PageReferrer;
        RefreshDuplicateKeys();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateSpamScore(decimal spamScore)
    {
        if (spamScore is < 0 or > 1)
            throw new DomainException("SpamScore deve estar entre 0 e 1.");

        SpamScore = spamScore;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearSensitiveClientData()
    {
        if (ClientIp is null && ClientUserAgent is null)
            return;

        ClientIp = null;
        ClientUserAgent = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AnonymizePersonalData()
    {
        var anonymizedEmail = $"anon-{Id:N}@anonymous.invalid";

        Name = "Anonimizado";
        Email = global::BeTre.Leads.Domain.Shared.ValueObjects.Email.Create(anonymizedEmail);
        Message = "[anonimizado]";
        Phone = null;
        Subject = null;
        ClientIp = null;
        ClientUserAgent = null;
        RefreshDuplicateKeys();
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdoptQualificationFrom(Lead source)
    {
        if (source is null)
            throw new ArgumentNullException(nameof(source));

        if (QualifiedAt is not null ||
            ConvertedCompanyId is not null ||
            ConvertedContactId is not null ||
            ConvertedOpportunityId is not null ||
            source.QualifiedAt is null)
        {
            return;
        }

        Status = source.Status == LeadStatus.Discarded ? Status : LeadStatus.Processed;
        QualifiedAt = source.QualifiedAt;
        QualifiedByUserId = source.QualifiedByUserId;
        ConvertedCompanyId = source.ConvertedCompanyId;
        ConvertedContactId = source.ConvertedContactId;
        ConvertedOpportunityId = source.ConvertedOpportunityId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetPriority(LeadPriority priority)
    {
        if (Priority == priority)
            return;

        Priority = priority;
        UpdatedAt = DateTime.UtcNow;
    }

    public LeadScore RecalculateScore(
        string? sourceCode,
        DateTime? lastInteractionAtUtc,
        DateTime nowUtc)
    {
        var score = LeadScoringPolicy.Evaluate(new LeadScoringInput(
            SourceCode: sourceCode,
            Phone: Phone,
            Company: Company,
            Service: Service,
            Subject: Subject,
            Message: Message,
            SpamScore: SpamScore,
            CreatedAtUtc: CreatedAt,
            LastInteractionAtUtc: lastInteractionAtUtc,
            NowUtc: nowUtc));

        Score = score.Total;
        ScoreVersion = LeadScoringPolicy.Version;
        ScoreUpdatedAt = nowUtc;

        return score;
    }

    public void AssignSource(Guid? sourceId)
    {
        if (SourceId == sourceId)
            return;

        SourceId = sourceId;
        UpdatedAt = DateTime.UtcNow;
    }

    internal void RefreshDuplicateKeys()
    {
        NormalizedEmail = DuplicateNormalizer.Email(Email.Value);
        NormalizedPhone = DuplicateNormalizer.Phone(Phone);
        NormalizedName = DuplicateNormalizer.Text(Name);
        NormalizedCompany = DuplicateNormalizer.Text(Company);
    }

}
