namespace BeTre.Leads.Application.Auth;

public static class Capabilities
{

    public const string LeadsRead = "leads.read";

    public const string LeadsReadSensitive = "leads.read-sensitive";
    public const string LeadsWrite = "leads.write";
    public const string LeadsAssign = "leads.assign";
    public const string LeadsQualify = "leads.qualify";
    public const string LeadsMerge = "leads.merge";
    public const string LeadsDelete = "leads.delete";

    public const string CompaniesRead = "companies.read";
    public const string CompaniesWrite = "companies.write";
    public const string CompaniesMerge = "companies.merge";
    public const string CompaniesArchive = "companies.archive";

    public const string ContactsRead = "contacts.read";
    public const string ContactsWrite = "contacts.write";
    public const string ContactsMerge = "contacts.merge";
    public const string ContactsDelete = "contacts.delete";

    public const string OpportunitiesRead = "opportunities.read";
    public const string OpportunitiesWrite = "opportunities.write";
    public const string OpportunitiesMoveStage = "opportunities.move-stage";
    public const string OpportunitiesClose = "opportunities.close";
    public const string OpportunitiesDelete = "opportunities.delete";

    public const string ActivitiesRead = "activities.read";
    public const string ActivitiesWrite = "activities.write";
    public const string ActivitiesComplete = "activities.complete";
    public const string ActivitiesDelete = "activities.delete";

    public const string EstimatesRead = "estimates.read";
    public const string EstimatesWrite = "estimates.write";
    public const string EstimatesApprove = "estimates.approve";
    public const string EstimatesDelete = "estimates.delete";

    public const string ProposalsRead = "proposals.read";
    public const string ProposalsWrite = "proposals.write";
    public const string ProposalsSend = "proposals.send";
    public const string ProposalsDecide = "proposals.decide";
    public const string ProposalsExport = "proposals.export";

    public const string ProposalsDelete = "proposals.delete";

    public const string AttachmentsRead = "attachments.read";
    public const string AttachmentsWrite = "attachments.write";
    public const string AttachmentsDownload = "attachments.download";

    public const string NotesRead = "notes.read";
    public const string NotesWrite = "notes.write";
    public const string TimelineRead = "timeline.read";
    public const string TimelineWrite = "timeline.write";

    public const string NotificationsReadOwn = "notifications.read-own";
    public const string NotificationsManageOwn = "notifications.manage-own";

    public const string CatalogRead = "catalog.read";
    public const string CatalogWrite = "catalog.write";
    public const string CatalogDelete = "catalog.delete";

    public const string PipelineConfigRead = "pipeline-config.read";
    public const string PipelineConfigWrite = "pipeline-config.write";

    public const string PipelineConfigDelete = "pipeline-config.delete";

    public const string CommunicationTemplatesRead = "communication-templates.read";

    public const string CommunicationTemplatesWrite = "communication-templates.write";

    public const string CommunicationAutomationsRead = "communication-automations.read";

    public const string CommunicationAutomationsWrite = "communication-automations.write";

    public const string CrmRead = "crm.read";
    public const string SearchRead = "search.read";

    public const string AuditRead = "audit.read";

    public const string LgpdRead = "lgpd.read";
    public const string LgpdExport = "lgpd.export";
    public const string LgpdAnonymize = "lgpd.anonymize";

    public const string UsersRead = "users.read";
    public const string UsersWrite = "users.write";
    public const string UsersResetPassword = "users.reset-password";
    public const string UsersDelete = "users.delete";

    public static readonly IReadOnlyList<string> All =
    [
        LeadsRead, LeadsReadSensitive, LeadsWrite, LeadsAssign, LeadsQualify, LeadsMerge, LeadsDelete,
        CompaniesRead, CompaniesWrite, CompaniesMerge, CompaniesArchive,
        ContactsRead, ContactsWrite, ContactsMerge, ContactsDelete,
        OpportunitiesRead, OpportunitiesWrite, OpportunitiesMoveStage, OpportunitiesClose, OpportunitiesDelete,
        ActivitiesRead, ActivitiesWrite, ActivitiesComplete, ActivitiesDelete,
        EstimatesRead, EstimatesWrite, EstimatesApprove, EstimatesDelete,
        ProposalsRead, ProposalsWrite, ProposalsSend, ProposalsDecide, ProposalsExport, ProposalsDelete,
        AttachmentsRead, AttachmentsWrite, AttachmentsDownload,
        NotesRead, NotesWrite, TimelineRead, TimelineWrite,
        NotificationsReadOwn, NotificationsManageOwn,
        CatalogRead, CatalogWrite, CatalogDelete,
        PipelineConfigRead, PipelineConfigWrite, PipelineConfigDelete,
        CommunicationTemplatesRead, CommunicationTemplatesWrite,
        CommunicationAutomationsRead, CommunicationAutomationsWrite,
        CrmRead, SearchRead,
        AuditRead,
        LgpdRead, LgpdExport, LgpdAnonymize,
        UsersRead, UsersWrite, UsersResetPassword, UsersDelete,
    ];

    public static readonly IReadOnlyList<string> Destructive =
    [
        LeadsDelete, LeadsMerge,
        CompaniesMerge,
        ContactsDelete, ContactsMerge,
        OpportunitiesDelete,
        ActivitiesDelete,
        EstimatesDelete,
        ProposalsDelete,
        CatalogDelete,
        PipelineConfigDelete,
        UsersDelete,
        LgpdAnonymize,
    ];

    public static readonly IReadOnlyList<string> Sensitive =
    [
        LeadsReadSensitive,
        LgpdRead, LgpdExport, LgpdAnonymize,
        AuditRead,
        UsersRead, UsersWrite, UsersResetPassword, UsersDelete,
    ];

    public static readonly IReadOnlyList<string> ReadOnly =
    [
        LeadsRead, LeadsReadSensitive, CompaniesRead, ContactsRead, OpportunitiesRead, ActivitiesRead,
        EstimatesRead, ProposalsRead, ProposalsExport, AttachmentsRead, AttachmentsDownload,
        NotesRead, TimelineRead, NotificationsReadOwn,
        CatalogRead, PipelineConfigRead, CommunicationTemplatesRead, CommunicationAutomationsRead,
        CrmRead, SearchRead, AuditRead, LgpdRead,
        UsersRead,
    ];
}
