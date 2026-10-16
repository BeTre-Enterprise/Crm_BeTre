using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication.Automation;

public sealed class AutomationRule
{
    public const int MaxNameLength = 120;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public AutomationRuleType Type { get; private set; }

    public Guid TemplateId { get; private set; }

    public bool IsActive { get; private set; }

    public int SendHourLocal { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    private AutomationRule() { }

    public static AutomationRule Create(
        string name,
        AutomationRuleType type,
        Guid templateId,
        int sendHourLocal,
        Guid? actorId)
    {
        var rule = new AutomationRule
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = actorId,
            IsActive = false,
        };

        rule.Apply(name, type, templateId, sendHourLocal);
        return rule;
    }

    public void Update(
        string name,
        AutomationRuleType type,
        Guid templateId,
        int sendHourLocal,
        Guid? actorId)
    {
        Apply(name, type, templateId, sendHourLocal);
        Touch(actorId);
    }

    public void Activate(Guid? actorId)
    {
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

    public bool IsDueAt(TimeOnly localTime) => localTime.Hour >= SendHourLocal;

    public ImportantDates.ImportantDateType TargetDateType => Type switch
    {
        AutomationRuleType.PersonBirthday => ImportantDates.ImportantDateType.PersonBirthday,
        AutomationRuleType.CompanyAnniversary => ImportantDates.ImportantDateType.CompanyAnniversary,
        AutomationRuleType.RelationshipAnniversary => ImportantDates.ImportantDateType.RelationshipStart,
        _ => throw new DomainException("Tipo de automacao sem data correspondente."),
    };

    private void Apply(string name, AutomationRuleType type, Guid templateId, int sendHourLocal)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("A regra precisa de um nome.");

        if (name.Length > MaxNameLength)
            throw new DomainException($"O nome passa de {MaxNameLength} caracteres.");

        if (!Enum.IsDefined(type))
            throw new DomainException("Tipo de automacao desconhecido.");

        if (templateId == Guid.Empty)
            throw new DomainException("A regra precisa de um template.");

        if (sendHourLocal is < 0 or > 23)
            throw new DomainException("A hora de envio deve estar entre 0 e 23.");

        Name = name.Trim();
        Type = type;
        TemplateId = templateId;
        SendHourLocal = sendHourLocal;
    }

    private void Touch(Guid? actorId)
    {
        UpdatedAt = DateTime.UtcNow;
        UpdatedByUserId = actorId;
    }
}
