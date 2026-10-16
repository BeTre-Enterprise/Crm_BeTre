namespace BeTre.Leads.Application.Modules.Notifications.Interfaces;

public sealed record OpportunityAttentionSignal(
    Guid OpportunityId,
    string Title,
    Guid OwnerUserId,
    string StageName,
    int DaysInStage,
    int? StageAttentionDays,
    bool IsStalled);

public interface INotificationPipelineReader
{
    Task<IReadOnlyList<OpportunityAttentionSignal>> GetOpportunityAttentionAsync(
        DateTime nowUtc,
        int limit,
        CancellationToken ct);
}
