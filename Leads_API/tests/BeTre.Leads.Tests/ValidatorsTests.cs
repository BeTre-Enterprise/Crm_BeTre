using BeTre.Leads.Application.DTOs;
using BeTre.Leads.Application.Validation;
using FluentValidation.TestHelper;
using Xunit;

public class ValidatorsTests
{
    [Fact]
    public void Valid_lead_request_ok()
    {
        var v = new LeadCreateRequestValidator();
        var req = new LeadCreateRequest(
        name: "Luis Fernando",
        email: "luis@example.com",
        message: "Quero falar com a equipe",
        consentAccepted: true,
        consentVersion: "v1.0",
        phone: null, company: null, subject: null, service: null,
        source: null, lang: "pt-BR",
        utmSource: null, utmMedium: null, utmCampaign: null, utmTerm: null, utmContent: null,
        page: new PageDto("/empresa", "https://google.com"),
        client: new ClientDto("1.1.1.1", "UA"),
        captchaToken: new string('x', 20)
        );
        var res = v.TestValidate(req);
        res.ShouldNotHaveAnyValidationErrors();
    }
}