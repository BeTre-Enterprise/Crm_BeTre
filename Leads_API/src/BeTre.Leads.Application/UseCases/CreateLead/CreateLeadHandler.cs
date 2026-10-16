using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.DTOs;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Domain.Leads;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Application.UseCases.CreateLead;

public sealed class CreateLeadHandler : ICreateLeadHandler
{
    private readonly ILeadRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ICaptchaValidator _captcha;
    private readonly IEmailSender _email;
    private readonly IAuditWriter _audit;
    private readonly IValidator<LeadCreateRequest> _validator;
    private readonly ILogger<CreateLeadHandler> _logger;

    public CreateLeadHandler(
        ILeadRepository repo,
        IUnitOfWork uow,
        ICaptchaValidator captcha,
        IEmailSender email,
        IAuditWriter audit,
        IValidator<LeadCreateRequest> validator,
        ILogger<CreateLeadHandler> logger)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _uow = uow ?? throw new ArgumentNullException(nameof(uow));
        _captcha = captcha ?? throw new ArgumentNullException(nameof(captcha));
        _email = email ?? throw new ArgumentNullException(nameof(email));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<LeadCreateResponse> Handle(LeadCreateRequest req, CancellationToken ct)
    {

        await _validator.ValidateAndThrowAsync(req, ct);

        var remoteIp = req.client?.ip;
        var (isValid, score, provider) = await _captcha.ValidateAsync(req.captchaToken, remoteIp, ct);

        if (!isValid)
        {
            _logger.LogWarning("Captcha invalido (IP: {Ip})", remoteIp);
            throw new CaptchaValidationException();
        }

        var leadParams = MapToDomainParams(req, score, provider);

        var lead = Lead.Create(leadParams);

        await _repo.AddAsync(lead, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LeadCreate,
            EntityType: "Lead",
            EntityId: lead.Id.ToString(),
            MetadataJson: """{"origin":"public-form"}"""), ct);

        try
        {
            await _email.SendTeamNotificationAsync(lead, ct);
            await _email.SendAutoReplyAsync(lead, ct);

            lead.MarkEmailed();
            await _uow.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mails para Lead {Id}", lead.Id);
        }

        return new LeadCreateResponse(
            Id: lead.Id,
            Status: lead.Status,
            ReceivedAt: lead.CreatedAt);
    }

    private static LeadCreateParams MapToDomainParams(
        LeadCreateRequest req,
        decimal? captchaScore,
        string captchaProvider)
    {
        return new LeadCreateParams(
            Name: req.name,
            Email: req.email,
            Message: req.message,
            ConsentAccepted: req.consentAccepted,
            ConsentVersion: req.consentVersion,
            Phone: req.phone,
            Company: req.company,
            Subject: req.subject,
            Service: req.service,
            Source: req.source,
            Lang: req.lang,
            UtmSource: req.utmSource,
            UtmMedium: req.utmMedium,
            UtmCampaign: req.utmCampaign,
            UtmTerm: req.utmTerm,
            UtmContent: req.utmContent,
            PagePath: req.page?.path,
            PageReferrer: req.page?.referrer,
            ClientIp: req.client?.ip,
            ClientUserAgent: req.client?.userAgent,
            CaptchaProvider: captchaProvider,
            CaptchaScore: captchaScore,
            SpamScore: null
        );
    }
}
