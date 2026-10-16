using BeTre.Leads.Application.Modules.Analytics.Dtos;

namespace BeTre.Leads.Application.Modules.Analytics.Interfaces;

public interface ICommercialAnalyticsService
{
    Task<PipelineAnalyticsDto> GetPipelineAsync(AnalyticsQueryRequest request, CancellationToken ct);

    Task<ConversionAnalyticsDto> GetConversionAsync(AnalyticsQueryRequest request, CancellationToken ct);
}
