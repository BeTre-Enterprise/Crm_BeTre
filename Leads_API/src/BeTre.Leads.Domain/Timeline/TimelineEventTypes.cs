namespace BeTre.Leads.Domain.Timeline;

public static class TimelineEventTypes
{

    public const string LeadCreated = "LeadCreated";
    public const string LeadAssigned = "LeadAssigned";
    public const string LeadProcessed = "LeadProcessed";
    public const string LeadDiscarded = "LeadDiscarded";
    public const string LeadConverted = "LeadConverted";
    public const string LeadPriorityChanged = "LeadPriorityChanged";
    public const string LeadMerged = "LeadMerged";

    public const string CompanyCreated = "CompanyCreated";
    public const string CompanyUpdated = "CompanyUpdated";
    public const string CompanyArchived = "CompanyArchived";
    public const string CompanyUnarchived = "CompanyUnarchived";
    public const string CompanyOwnerChanged = "CompanyOwnerChanged";
    public const string CompanyMerged = "CompanyMerged";
    public const string ContactCreated = "ContactCreated";
    public const string ContactUpdated = "ContactUpdated";
    public const string ContactRemoved = "ContactRemoved";
    public const string ContactOwnerChanged = "ContactOwnerChanged";
    public const string ContactMerged = "ContactMerged";

    public const string OpportunityCreated = "OpportunityCreated";
    public const string OpportunityUpdated = "OpportunityUpdated";
    public const string OpportunityStageChanged = "OpportunityStageChanged";
    public const string OpportunityValueChanged = "OpportunityValueChanged";
    public const string OpportunityOwnerChanged = "OpportunityOwnerChanged";
    public const string OpportunityWon = "OpportunityWon";
    public const string OpportunityLost = "OpportunityLost";
    public const string OpportunityReopened = "OpportunityReopened";
    public const string OpportunityRemoved = "OpportunityRemoved";

    public const string ActivityCreated = "ActivityCreated";
    public const string ActivityCompleted = "ActivityCompleted";
    public const string ActivityUpdated = "ActivityUpdated";
    public const string ActivityCancelled = "ActivityCancelled";

    public const string EstimateCreated = "EstimateCreated";
    public const string EstimateUpdated = "EstimateUpdated";
    public const string EstimateApproved = "EstimateApproved";
    public const string EstimateCloned = "EstimateCloned";
    public const string EstimateRemoved = "EstimateRemoved";
    public const string ProposalCreated = "ProposalCreated";
    public const string ProposalCreatedFromEstimate = "ProposalCreatedFromEstimate";
    public const string ProposalUpdated = "ProposalUpdated";
    public const string ProposalSent = "ProposalSent";
    public const string ProposalAccepted = "ProposalAccepted";
    public const string ProposalRejected = "ProposalRejected";
    public const string ProposalCancelled = "ProposalCancelled";

    public const string CommunicationSent = "CommunicationSent";

    public const string CommunicationFailed = "CommunicationFailed";

    public const string Contact = "Contact";
    public const string Message = "Message";
    public const string Meeting = "Meeting";
    public const string MeetingMinutes = "MeetingMinutes";
    public const string Proposal = "Proposal";
    public const string Attachment = "Attachment";
    public const string Note = "Note";
    public const string StageChange = "StageChange";
    public const string Other = "Other";

    public static readonly string[] ManualEntry =
    [
        Contact,
        Message,
        Meeting,
        MeetingMinutes,
        Proposal,
        Attachment,
        Note,
        StageChange,
        Other
    ];

    public static readonly string[] Supported =
    [
        LeadCreated,
        LeadAssigned,
        LeadProcessed,
        LeadDiscarded,
        LeadConverted,
        LeadPriorityChanged,
        LeadMerged,
        CompanyCreated,
        CompanyUpdated,
        CompanyArchived,
        CompanyUnarchived,
        CompanyOwnerChanged,
        CompanyMerged,
        ContactCreated,
        ContactUpdated,
        ContactRemoved,
        ContactOwnerChanged,
        ContactMerged,
        OpportunityCreated,
        OpportunityUpdated,
        OpportunityStageChanged,
        OpportunityValueChanged,
        OpportunityOwnerChanged,
        OpportunityWon,
        OpportunityLost,
        OpportunityReopened,
        OpportunityRemoved,
        ActivityCreated,
        ActivityCompleted,
        ActivityUpdated,
        ActivityCancelled,
        EstimateCreated,
        EstimateUpdated,
        EstimateApproved,
        EstimateCloned,
        EstimateRemoved,
        ProposalCreated,
        ProposalCreatedFromEstimate,
        ProposalUpdated,
        ProposalSent,
        ProposalAccepted,
        ProposalRejected,
        ProposalCancelled,
        CommunicationSent,
        CommunicationFailed,
        Contact,
        Message,
        Meeting,
        MeetingMinutes,
        Proposal,
        Attachment,
        Note,
        StageChange,
        Other
    ];

    public static bool IsSupported(string? value) =>
        Supported.Contains(value, StringComparer.Ordinal);

    public static string NormalizeManual(string? value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized))
            return "";

        var exact = ManualEntry.FirstOrDefault(x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return exact;

        return normalized.ToLowerInvariant() switch
        {
            "contato" => Contact,
            "mensagem" => Message,
            "reuniao" or "reunião" => Meeting,
            "ata" or "meeting_minutes" => MeetingMinutes,
            "proposta" => Proposal,
            "anexo" => Attachment,
            "observacao" or "observação" => Note,
            "mudancaetapa" or "mudançaetapa" or "stage_change" => StageChange,
            "outro" => Other,
            _ => ""
        };
    }
}
