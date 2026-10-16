using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Automation;

namespace BeTre.Leads.Application.Modules.Communication.Dtos;

public sealed record AutomationRuleDto(
    Guid Id,
    string Name,
    AutomationRuleType Type,
    Guid TemplateId,
    string? TemplateName,
    string? TemplateCode,
    bool TemplateIsActive,
    CommunicationChannel Channel,
    CommunicationPurpose Purpose,
    bool IsActive,
    int SendHourLocal,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record AutomationRuleUpsertRequest(
    string Name,
    AutomationRuleType Type,
    Guid TemplateId,
    int SendHourLocal);

public sealed record CommunicationDeliveryDto(
    Guid Id,
    Guid RuleId,
    string? RuleName,
    Guid TemplateId,
    int TemplateRevisionNumber,
    Guid ContactId,
    Guid? CompanyId,
    CommunicationChannel Channel,
    CommunicationPurpose Purpose,
    DeliveryStatus Status,
    DeliverySkipReason SkipReason,
    DeliveryFailureKind FailureKind,
    int Attempts,
    DateOnly ScheduledFor,
    int OccurrenceYear,
    DateTime CreatedAt,
    DateTime? SentAt,

    bool CanRetry);

public sealed record AutomationRunSummaryDto(
    DateOnly Day,
    int RulesEvaluated,
    int Processed,
    int Sent,
    int Skipped,
    int Failed,
    int AlreadyHandled,
    int WithoutRecipient);
