using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Shared.ValueObjects;

namespace BeTre.Leads.Domain.Leads;

public sealed partial class Lead
{

    public static Lead Create(LeadCreateParams p)
    {
        if (string.IsNullOrWhiteSpace(p.Name))
            throw new DomainException("Nome é obrigatório.", DomainErrorCode.LeadNameRequired, nameof(Lead.Name));

        if (string.IsNullOrWhiteSpace(p.Message))
            throw new DomainException("Mensagem é obrigatória.", DomainErrorCode.LeadMessageRequired, nameof(Lead.Message));

        if (string.IsNullOrWhiteSpace(p.Email))
            throw new DomainException("Email é obrigatório.", DomainErrorCode.LeadEmailRequired, nameof(Lead.Email));

        if (string.IsNullOrWhiteSpace(p.CaptchaProvider))
            throw new DomainException("CaptchaProvider é obrigatório.", DomainErrorCode.LeadCaptchaProviderRequired, nameof(Lead.CaptchaProvider));

        if (p.SpamScore is < 0 or > 1)
            throw new DomainException("SpamScore deve estar entre 0 e 1 quando informado.", DomainErrorCode.LeadSpamScoreOutOfRange, nameof(Lead.SpamScore));

        var consent = ConsentInfo.Create(p.ConsentAccepted, p.ConsentVersion);

        var lead = new Lead
        {
            Id = Guid.NewGuid(),
            Name = p.Name.Trim(),
            Email = Email.Create(p.Email),
            Message = p.Message.Trim(),

            Consent = consent,

            Phone = p.Phone,
            Company = p.Company,
            Subject = p.Subject,
            Service = p.Service,
            Source = p.Source,
            Lang = p.Lang,

            UtmSource = p.UtmSource,
            UtmMedium = p.UtmMedium,
            UtmCampaign = p.UtmCampaign,
            UtmTerm = p.UtmTerm,
            UtmContent = p.UtmContent,

            PagePath = p.PagePath,
            PageReferrer = p.PageReferrer,

            ClientIp = p.ClientIp,
            ClientUserAgent = p.ClientUserAgent,

            CaptchaProvider = p.CaptchaProvider,
            CaptchaScore = p.CaptchaScore,

            Status = LeadStatus.Created,
        };

        if (p.SpamScore is not null)
        {
            lead.SpamScore = p.SpamScore;
        }

        lead.RefreshDuplicateKeys();

        return lead;
    }
}
