using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Tests.Leads;

internal static class LeadFixtures
{
    public static Lead Create(
        string? phone = null,
        string? company = null,
        string? service = null,
        string? subject = null,
        string message = "Preciso de um orcamento.",
        decimal? spamScore = null)
    {
        return Lead.Create(new LeadCreateParams(
            Name: "Fulano de Tal",
            Email: $"fulano-{Guid.NewGuid():N}@exemplo.com",
            Message: message,
            ConsentAccepted: true,
            ConsentVersion: "v1",
            Phone: phone,
            Company: company,
            Subject: subject,
            Service: service,
            Source: null,
            Lang: "pt-BR",
            UtmSource: null,
            UtmMedium: null,
            UtmCampaign: null,
            UtmTerm: null,
            UtmContent: null,
            PagePath: null,
            PageReferrer: null,
            ClientIp: null,
            ClientUserAgent: null,
            CaptchaProvider: "test",
            CaptchaScore: null,
            SpamScore: spamScore));
    }
}
