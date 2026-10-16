using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Domain.Communication.Automation;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public interface IRelationshipAutomationService
{
    Task<IReadOnlyCollection<AutomationRuleDto>> ListRulesAsync(bool? onlyActive, CancellationToken ct);

    Task<AutomationRuleDto?> GetRuleAsync(Guid id, CancellationToken ct);

    Task<AutomationRuleDto> CreateRuleAsync(AutomationRuleUpsertRequest request, CancellationToken ct);

    Task<AutomationRuleDto?> UpdateRuleAsync(
        Guid id,
        AutomationRuleUpsertRequest request,
        CancellationToken ct);

    Task<AutomationRuleDto?> ActivateRuleAsync(Guid id, CancellationToken ct);

    Task<AutomationRuleDto?> DeactivateRuleAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyCollection<CommunicationDeliveryDto>> ListDeliveriesAsync(
        Guid? ruleId,
        DeliveryStatus? status,
        int take,
        CancellationToken ct);

    Task<AutomationRunSummaryDto> RunAsync(DateOnly day, TimeOnly localTime, CancellationToken ct);

    Task<CommunicationDeliveryDto?> RetryAsync(Guid deliveryId, CancellationToken ct);
}
