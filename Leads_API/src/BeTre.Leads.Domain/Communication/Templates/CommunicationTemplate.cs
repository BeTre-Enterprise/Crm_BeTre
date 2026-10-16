using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication.Templates;

public sealed class CommunicationTemplate
{
    public const int MaxCodeLength = 60;
    public const int MaxNameLength = 120;

    private readonly List<CommunicationTemplateRevision> _revisions = new();

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Code { get; private set; } = default!;

    public string Name { get; private set; } = default!;
    public CommunicationTemplateCategory Category { get; private set; }
    public CommunicationChannel Channel { get; private set; }
    public CommunicationPurpose Purpose { get; private set; }

    public bool IsActive { get; private set; }

    public int CurrentRevisionNumber { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public IReadOnlyCollection<CommunicationTemplateRevision> Revisions => _revisions;

    private CommunicationTemplate() { }

    public static CommunicationTemplate Create(
        string code,
        string name,
        CommunicationTemplateCategory category,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        string? subject,
        string body,
        IReadOnlyCollection<string> allowedVariables,
        Guid? actorId)
    {
        var template = new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = actorId,
            IsActive = false,
        };

        template.ApplyIdentity(code, name, category, channel, purpose);
        template.AddRevision(subject, body, allowedVariables, actorId);
        return template;
    }

    public void UpdateIdentity(
        string name,
        CommunicationTemplateCategory category,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        Guid? actorId)
    {
        ApplyIdentity(Code, name, category, channel, purpose);
        Touch(actorId);
    }

    public CommunicationTemplateRevision AddRevision(
        string? subject,
        string body,
        IReadOnlyCollection<string> allowedVariables,
        Guid? actorId)
    {
        if (Channel == CommunicationChannel.WhatsApp && !string.IsNullOrWhiteSpace(subject))
            throw new DomainException("WhatsApp nao tem assunto.");

        if (Channel == CommunicationChannel.Email && string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Um e-mail precisa de assunto.");

        var revision = CommunicationTemplateRevision.Create(
            Id,
            CurrentRevisionNumber + 1,
            subject,
            body,
            allowedVariables,
            actorId);

        _revisions.Add(revision);
        CurrentRevisionNumber = revision.Number;
        Touch(actorId);
        return revision;
    }

    public CommunicationTemplateRevision CurrentRevision() =>
        _revisions.SingleOrDefault(revision => revision.Number == CurrentRevisionNumber)
        ?? throw new DomainException("O template esta sem a revisao vigente.");

    public void Activate(Guid? actorId)
    {
        _ = CurrentRevision();
        if (IsActive) return;

        IsActive = true;
        Touch(actorId);
    }

    public void Deactivate(Guid? actorId)
    {
        if (!IsActive) return;

        IsActive = false;
        Touch(actorId);
    }

    private void ApplyIdentity(
        string code,
        string name,
        CommunicationTemplateCategory category,
        CommunicationChannel channel,
        CommunicationPurpose purpose)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("O template precisa de um codigo.");

        if (code.Length > MaxCodeLength)
            throw new DomainException($"O codigo passa de {MaxCodeLength} caracteres.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O template precisa de um nome.");

        if (name.Length > MaxNameLength)
            throw new DomainException($"O nome passa de {MaxNameLength} caracteres.");

        if (!Enum.IsDefined(category))
            throw new DomainException("Categoria de template desconhecida.");

        if (!Enum.IsDefined(channel))
            throw new DomainException("Canal desconhecido.");

        if (!Enum.IsDefined(purpose))
            throw new DomainException("Finalidade desconhecida.");

        Code = code.Trim();
        Name = name.Trim();
        Category = category;
        Channel = channel;
        Purpose = purpose;
    }

    private void Touch(Guid? actorId)
    {
        UpdatedAt = DateTime.UtcNow;
        UpdatedByUserId = actorId;
    }
}
