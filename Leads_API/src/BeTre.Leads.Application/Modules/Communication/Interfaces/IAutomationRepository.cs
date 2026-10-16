using BeTre.Leads.Domain.Communication.Automation;
using BeTre.Leads.Domain.ImportantDates;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public sealed record AutomationTarget(
    Guid ImportantDateId,

    Guid? ContactId,
    Guid? CompanyId,
    string ContactName,
    string? Email,
    string? WhatsApp,
    string? CompanyName,
    int Day,
    int Month,
    int? Year);

public interface IAutomationRepository
{
    Task<IReadOnlyList<AutomationRule>> ListRulesAsync(bool? onlyActive, CancellationToken ct);

    Task<AutomationRule?> FindRuleAsync(Guid id, CancellationToken ct);

    Task AddRuleAsync(AutomationRule rule, CancellationToken ct);

    Task<IReadOnlyList<AutomationTarget>> FindCandidatesAsync(
        ImportantDateType type,
        int month,
        CancellationToken ct);

    Task<CommunicationDelivery?> FindDeliveryAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<CommunicationDelivery>> ListDeliveriesAsync(
        Guid? ruleId,
        DeliveryStatus? status,
        int take,
        CancellationToken ct);

    Task<IReadOnlySet<string>> ExistingKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct);

    Task AddDeliveryAsync(CommunicationDelivery delivery, CancellationToken ct);

    Task<AutomationTarget?> FindRecipientAsync(Guid contactId, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, string>> RuleNamesAsync(
        IReadOnlyCollection<Guid> ruleIds,
        CancellationToken ct);
}
