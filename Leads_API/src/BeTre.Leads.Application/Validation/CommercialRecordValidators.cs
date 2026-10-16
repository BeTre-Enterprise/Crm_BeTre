using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class NoteCreateRequestValidator : AbstractValidator<NoteCreateRequest>
{
    public NoteCreateRequestValidator()
    {
        RuleFor(x => x.entityType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.entityId).NotEmpty();
        RuleFor(x => x.text).NotEmpty().MinimumLength(3).MaximumLength(4000);
    }
}

public sealed class AttachmentMetadataCreateRequestValidator : AbstractValidator<AttachmentMetadataCreateRequest>
{
    public AttachmentMetadataCreateRequestValidator()
    {
        RuleFor(x => x.entityType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.entityId).NotEmpty();
        RuleFor(x => x.fileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.contentType).NotEmpty().MaximumLength(120);
        RuleFor(x => x.sizeBytes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.externalReference).MaximumLength(1000);
        RuleFor(x => x.notes).MaximumLength(1000);
    }
}
