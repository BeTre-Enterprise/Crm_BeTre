using System.Text.RegularExpressions;
using BeTre.Leads.Application.DTOs;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class LeadCreateRequestValidator : AbstractValidator<LeadCreateRequest>
{
    public LeadCreateRequestValidator()
    {
        var nameRegex = new Regex("^[A-Za-zÀ-ÖØ-öø-ÿ' -]{2,120}$", RegexOptions.Compiled);

        RuleFor(x => x.name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .Must(v => nameRegex.IsMatch(v))
            .WithMessage("Nome inválido (2–120 chars; letras, espaços, hífen, apóstrofo).");

        RuleFor(x => x.email)
            .NotEmpty().WithMessage("E-mail é obrigatório.")
            .MaximumLength(254)
            .EmailAddress().WithMessage("Formato de e-mail inválido.");

        RuleFor(x => x.message)
            .NotEmpty().WithMessage("Mensagem é obrigatória.")
            .MinimumLength(1)
            .MaximumLength(2000)
            .WithMessage("Mensagem deve ter entre 1 e 2000 caracteres.");

        RuleFor(x => x.consentAccepted)
            .Equal(true)
            .WithMessage("É necessário aceitar os termos de consentimento.");

        RuleFor(x => x.captchaToken)
            .NotEmpty().WithMessage("Captcha é obrigatório.")
            .MinimumLength(10)
            .MaximumLength(5000)
            .WithMessage("Captcha inválido.");

        RuleFor(x => x.consentVersion).MaximumLength(20);
        RuleFor(x => x.phone).MaximumLength(40);
        RuleFor(x => x.company).MaximumLength(120);
        RuleFor(x => x.subject).MaximumLength(120);
        RuleFor(x => x.service).MaximumLength(120);
        RuleFor(x => x.source).MaximumLength(60);
        RuleFor(x => x.lang).MaximumLength(10);
        RuleFor(x => x.utmSource).MaximumLength(120);
        RuleFor(x => x.utmMedium).MaximumLength(120);
        RuleFor(x => x.utmCampaign).MaximumLength(120);
        RuleFor(x => x.utmTerm).MaximumLength(120);
        RuleFor(x => x.utmContent).MaximumLength(120);

        When(x => x.page is not null, () =>
        {
            RuleFor(x => x.page!.path).MaximumLength(300);
            RuleFor(x => x.page!.referrer).MaximumLength(500);
        });

        When(x => x.client is not null, () =>
        {
            RuleFor(x => x.client!.ip).MaximumLength(64);
            RuleFor(x => x.client!.userAgent).MaximumLength(500);
        });
    }
}
