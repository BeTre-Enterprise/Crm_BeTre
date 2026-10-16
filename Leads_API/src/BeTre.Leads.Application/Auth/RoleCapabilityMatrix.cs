namespace BeTre.Leads.Application.Auth;

public static class RoleCapabilityMatrix
{
    private static readonly IReadOnlyDictionary<string, OwnershipScope> AdminGrants =
        Capabilities.All.ToDictionary(capability => capability, _ => OwnershipScope.All);

    private static readonly IReadOnlyDictionary<string, OwnershipScope> ManagerGrants =
        new Dictionary<string, OwnershipScope>
        {

            [Capabilities.LeadsRead] = OwnershipScope.All,
            [Capabilities.LeadsWrite] = OwnershipScope.All,
            [Capabilities.LeadsAssign] = OwnershipScope.All,
            [Capabilities.LeadsQualify] = OwnershipScope.All,
            [Capabilities.LeadsMerge] = OwnershipScope.All,
            [Capabilities.LeadsDelete] = OwnershipScope.All,

            [Capabilities.CompaniesRead] = OwnershipScope.All,
            [Capabilities.CompaniesWrite] = OwnershipScope.All,
            [Capabilities.CompaniesMerge] = OwnershipScope.All,
            [Capabilities.CompaniesArchive] = OwnershipScope.All,

            [Capabilities.ContactsRead] = OwnershipScope.All,
            [Capabilities.ContactsWrite] = OwnershipScope.All,
            [Capabilities.ContactsMerge] = OwnershipScope.All,
            [Capabilities.ContactsDelete] = OwnershipScope.All,

            [Capabilities.OpportunitiesRead] = OwnershipScope.All,
            [Capabilities.OpportunitiesWrite] = OwnershipScope.All,
            [Capabilities.OpportunitiesMoveStage] = OwnershipScope.All,
            [Capabilities.OpportunitiesClose] = OwnershipScope.All,
            [Capabilities.OpportunitiesDelete] = OwnershipScope.All,

            [Capabilities.ActivitiesRead] = OwnershipScope.All,
            [Capabilities.ActivitiesWrite] = OwnershipScope.All,
            [Capabilities.ActivitiesComplete] = OwnershipScope.All,
            [Capabilities.ActivitiesDelete] = OwnershipScope.All,

            [Capabilities.EstimatesRead] = OwnershipScope.All,
            [Capabilities.EstimatesWrite] = OwnershipScope.All,
            [Capabilities.EstimatesApprove] = OwnershipScope.All,
            [Capabilities.EstimatesDelete] = OwnershipScope.All,

            [Capabilities.ProposalsRead] = OwnershipScope.All,
            [Capabilities.ProposalsWrite] = OwnershipScope.All,
            [Capabilities.ProposalsSend] = OwnershipScope.All,
            [Capabilities.ProposalsDecide] = OwnershipScope.All,
            [Capabilities.ProposalsExport] = OwnershipScope.All,

            [Capabilities.AttachmentsRead] = OwnershipScope.All,
            [Capabilities.AttachmentsWrite] = OwnershipScope.All,
            [Capabilities.AttachmentsDownload] = OwnershipScope.All,

            [Capabilities.NotesRead] = OwnershipScope.All,
            [Capabilities.NotesWrite] = OwnershipScope.All,
            [Capabilities.TimelineRead] = OwnershipScope.All,
            [Capabilities.TimelineWrite] = OwnershipScope.All,

            [Capabilities.NotificationsReadOwn] = OwnershipScope.Mine,
            [Capabilities.NotificationsManageOwn] = OwnershipScope.Mine,

            [Capabilities.CatalogRead] = OwnershipScope.All,
            [Capabilities.CatalogWrite] = OwnershipScope.All,
            [Capabilities.CatalogDelete] = OwnershipScope.All,

            [Capabilities.PipelineConfigRead] = OwnershipScope.All,
            [Capabilities.PipelineConfigWrite] = OwnershipScope.All,

            [Capabilities.CommunicationTemplatesRead] = OwnershipScope.All,
            [Capabilities.CommunicationTemplatesWrite] = OwnershipScope.All,
            [Capabilities.CommunicationAutomationsRead] = OwnershipScope.All,
            [Capabilities.CommunicationAutomationsWrite] = OwnershipScope.All,

            [Capabilities.CrmRead] = OwnershipScope.All,
            [Capabilities.SearchRead] = OwnershipScope.All,

            [Capabilities.AuditRead] = OwnershipScope.All,
        };

    private static readonly IReadOnlyDictionary<string, OwnershipScope> SalesGrants =
        new Dictionary<string, OwnershipScope>
        {

            [Capabilities.LeadsRead] = OwnershipScope.All,
            [Capabilities.LeadsWrite] = OwnershipScope.All,
            [Capabilities.LeadsQualify] = OwnershipScope.All,

            [Capabilities.CompaniesRead] = OwnershipScope.All,
            [Capabilities.CompaniesWrite] = OwnershipScope.All,
            [Capabilities.CompaniesArchive] = OwnershipScope.All,

            [Capabilities.ContactsRead] = OwnershipScope.All,
            [Capabilities.ContactsWrite] = OwnershipScope.All,

            [Capabilities.OpportunitiesRead] = OwnershipScope.All,
            [Capabilities.OpportunitiesWrite] = OwnershipScope.All,
            [Capabilities.OpportunitiesMoveStage] = OwnershipScope.All,
            [Capabilities.OpportunitiesClose] = OwnershipScope.All,

            [Capabilities.OpportunitiesDelete] = OwnershipScope.Mine,

            [Capabilities.ActivitiesRead] = OwnershipScope.All,
            [Capabilities.ActivitiesWrite] = OwnershipScope.All,
            [Capabilities.ActivitiesComplete] = OwnershipScope.All,
            [Capabilities.ActivitiesDelete] = OwnershipScope.Mine,

            [Capabilities.EstimatesRead] = OwnershipScope.All,
            [Capabilities.EstimatesWrite] = OwnershipScope.All,
            [Capabilities.EstimatesApprove] = OwnershipScope.All,
            [Capabilities.EstimatesDelete] = OwnershipScope.Mine,

            [Capabilities.ProposalsRead] = OwnershipScope.All,
            [Capabilities.ProposalsWrite] = OwnershipScope.All,
            [Capabilities.ProposalsSend] = OwnershipScope.All,
            [Capabilities.ProposalsDecide] = OwnershipScope.All,
            [Capabilities.ProposalsExport] = OwnershipScope.All,

            [Capabilities.AttachmentsRead] = OwnershipScope.All,
            [Capabilities.AttachmentsWrite] = OwnershipScope.All,
            [Capabilities.AttachmentsDownload] = OwnershipScope.All,

            [Capabilities.NotesRead] = OwnershipScope.All,
            [Capabilities.NotesWrite] = OwnershipScope.All,
            [Capabilities.TimelineRead] = OwnershipScope.All,
            [Capabilities.TimelineWrite] = OwnershipScope.All,

            [Capabilities.NotificationsReadOwn] = OwnershipScope.Mine,
            [Capabilities.NotificationsManageOwn] = OwnershipScope.Mine,

            [Capabilities.CatalogRead] = OwnershipScope.All,
            [Capabilities.CatalogWrite] = OwnershipScope.All,

            [Capabilities.CommunicationTemplatesRead] = OwnershipScope.All,
            [Capabilities.CommunicationAutomationsRead] = OwnershipScope.All,

            [Capabilities.PipelineConfigRead] = OwnershipScope.All,

            [Capabilities.CrmRead] = OwnershipScope.All,
            [Capabilities.SearchRead] = OwnershipScope.All,
        };

    private static readonly IReadOnlyDictionary<string, OwnershipScope> ReadOnlyGrants =
        new Dictionary<string, OwnershipScope>
        {
            [Capabilities.LeadsRead] = OwnershipScope.All,
            [Capabilities.CompaniesRead] = OwnershipScope.All,
            [Capabilities.ContactsRead] = OwnershipScope.All,
            [Capabilities.OpportunitiesRead] = OwnershipScope.All,
            [Capabilities.ActivitiesRead] = OwnershipScope.All,
            [Capabilities.EstimatesRead] = OwnershipScope.All,
            [Capabilities.ProposalsRead] = OwnershipScope.All,
            [Capabilities.AttachmentsRead] = OwnershipScope.All,
            [Capabilities.AttachmentsDownload] = OwnershipScope.All,
            [Capabilities.NotesRead] = OwnershipScope.All,
            [Capabilities.TimelineRead] = OwnershipScope.All,
            [Capabilities.CatalogRead] = OwnershipScope.All,
            [Capabilities.PipelineConfigRead] = OwnershipScope.All,
            [Capabilities.CommunicationTemplatesRead] = OwnershipScope.All,
            [Capabilities.CommunicationAutomationsRead] = OwnershipScope.All,
            [Capabilities.CrmRead] = OwnershipScope.All,
            [Capabilities.SearchRead] = OwnershipScope.All,

            [Capabilities.NotificationsReadOwn] = OwnershipScope.Mine,
            [Capabilities.NotificationsManageOwn] = OwnershipScope.Mine,
        };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, OwnershipScope>> Grants =
        new Dictionary<string, IReadOnlyDictionary<string, OwnershipScope>>(StringComparer.Ordinal)
        {
            [AuthRoles.Admin] = AdminGrants,
            [AuthRoles.GestorComercial] = ManagerGrants,
            [AuthRoles.Comercial] = SalesGrants,
            [AuthRoles.Leitura] = ReadOnlyGrants,
        };

    public static IReadOnlyDictionary<string, OwnershipScope> ForRole(string role) =>
        Grants.TryGetValue(role, out var grants) ? grants : new Dictionary<string, OwnershipScope>();

    public static OwnershipScope Resolve(IEnumerable<string> roles, string capability)
    {
        var widest = OwnershipScope.None;

        foreach (var role in roles)
        {
            if (ForRole(role).TryGetValue(capability, out var scope) && scope > widest)
                widest = scope;
        }

        return widest;
    }

    public static bool Allows(IEnumerable<string> roles, string capability) =>
        Resolve(roles, capability) != OwnershipScope.None;
}
