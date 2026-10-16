namespace BeTre.Leads.Domain.Communication.Automation;

public enum AutomationRuleType
{

    PersonBirthday = 1,

    CompanyAnniversary = 2,

    RelationshipAnniversary = 3,
}

public enum DeliveryStatus
{

    Pending = 1,

    Sent = 2,

    Failed = 3,

    Skipped = 4,

    Cancelled = 5,
}

public enum DeliverySkipReason
{
    None = 0,

    NotAllowed = 1,

    NoAddress = 2,

    TemplateInactive = 3,

    RenderFailed = 4,

    RuleInactive = 5,
}

public enum DeliveryFailureKind
{
    None = 0,
    Transient = 1,
    Permanent = 2,
    Configuration = 3,
}
