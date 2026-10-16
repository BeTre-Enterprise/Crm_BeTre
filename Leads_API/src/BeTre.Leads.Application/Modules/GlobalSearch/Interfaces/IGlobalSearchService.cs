using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;

namespace BeTre.Leads.Application.Modules.GlobalSearch.Interfaces;

public interface IGlobalSearchService
{
    Task<GlobalSearchResponseDto> SearchAsync(GlobalSearchRequest request, CancellationToken ct);
}
