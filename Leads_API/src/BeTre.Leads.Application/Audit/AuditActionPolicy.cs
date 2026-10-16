namespace BeTre.Leads.Application.Audit;

public static class AuditActionPolicy
{
    private static readonly HashSet<string> RecordsOrigin = new(StringComparer.Ordinal)
    {

        AuditActions.Login,
        AuditActions.LoginBlocked,
        AuditActions.RefreshTokenReuseDetected,
        AuditActions.EmailChangeRequest,
        AuditActions.AdminCheck,

        AuditActions.UserCreate,
        AuditActions.UserUpdate,
        AuditActions.UserActivate,
        AuditActions.UserDeactivate,
        AuditActions.UserDelete,
        AuditActions.UserResetPassword,

        AuditActions.LeadSensitiveRead,
        AuditActions.SensitiveDataPurged,
        AuditActions.LgpdDataSubjectExport,
        AuditActions.LgpdAnonymize,

        AuditActions.AttachmentDownload,

        AuditActions.LeadMerge,
        AuditActions.CompanyMerge,
        AuditActions.ContactMerge,
        AuditActions.LeadDelete,
        AuditActions.ContactDelete,
        AuditActions.OpportunityDelete,
        AuditActions.ActivityDelete,
        AuditActions.EstimateDelete,
        AuditActions.RateCardDelete,
    };

    public static bool RecordsRequestOrigin(string action) => RecordsOrigin.Contains(action);

    public static IReadOnlyCollection<string> ActionsRecordingOrigin => RecordsOrigin;
}
