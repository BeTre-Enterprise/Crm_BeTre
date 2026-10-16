using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;
using BeTre.Leads.Application.Modules.GlobalSearch.Interfaces;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.GlobalSearch;

public sealed class GlobalSearchService : IGlobalSearchService
{

    private const int PerTypeLimit = 5;

    private const int MinimumTermLength = 2;

    private readonly LeadsDbContext _db;

    public GlobalSearchService(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<GlobalSearchResponseDto> SearchAsync(
        GlobalSearchRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var term = (request.Query ?? string.Empty).Trim();
        if (term.Length < MinimumTermLength)
            return new GlobalSearchResponseDto([], []);

        var take = Math.Clamp(request.Limit, 1, 30);
        var scope = request.Scope ?? GlobalSearchScope.Empty;

        var digits = new string(term.Where(char.IsDigit).ToArray());

        var normalizedTerm = term.ToLowerInvariant();
        var hasDigits = digits.Length >= 4;

        var hits = new List<GlobalSearchHitDto>();
        var skipped = new List<GlobalSearchEntityType>();

        async Task CollectAsync(
            GlobalSearchEntityType type,
            string capability,
            Func<CancellationToken, Task<List<GlobalSearchHitDto>>> query)
        {
            if (!scope.Can(capability))
            {
                skipped.Add(type);
                return;
            }

            hits.AddRange(await query(ct));
        }

        await CollectAsync(GlobalSearchEntityType.Lead, Capabilities.LeadsRead, token =>
            _db.Leads.AsNoTracking()
                .Where(x => !x.IsDeleted &&
                    (x.Name.Contains(term) ||
                     (x.Company != null && x.Company.Contains(term)) ||

                     (x.NormalizedEmail != null && x.NormalizedEmail.Contains(normalizedTerm)) ||
                     (x.Subject != null && x.Subject.Contains(term)) ||
                     (hasDigits && x.Phone != null && x.Phone.Contains(digits))))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    Subtitle = x.Company ?? x.Subject,
                    MatchField = x.Name.Contains(term) ? "Nome" : x.Company != null && x.Company.Contains(term) ? "Empresa" : "Contato",

                    MatchValue = x.Name.Contains(term) ? x.Name : x.Company ?? x.NormalizedEmail ?? x.Name,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Lead,
                    x.Name,
                    x.Subtitle,
                    "/app/leads/" + x.Id,
                    new[] { new GlobalSearchMatchDto(x.MatchField, x.MatchValue) },
                    x.Rank + 28))
                .ToListAsync(token));

        var searchCompaniesByContact = scope.Can(Capabilities.ContactsRead);

        await CollectAsync(GlobalSearchEntityType.Company, Capabilities.CompaniesRead, token =>
            _db.Companies.AsNoTracking()
                .Where(x => !x.IsDeleted &&
                    (x.Name.Contains(term) ||
                     (x.TradeName != null && x.TradeName.Contains(term)) ||
                     (x.Industry != null && x.Industry.Contains(term)) ||
                     (hasDigits && x.Cnpj != null && x.Cnpj.Contains(digits)) ||
                     (searchCompaniesByContact && _db.Contacts.Any(contact =>
                         !contact.IsDeleted &&
                         contact.CompanyId == x.Id &&
                         contact.Name.Contains(term)))))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    Subtitle = x.TradeName ?? x.Industry,
                    MatchField = x.Name.Contains(term)
                        ? "Nome"
                        : x.TradeName != null && x.TradeName.Contains(term)
                            ? "Nome fantasia"
                            : x.Cnpj != null && hasDigits && x.Cnpj.Contains(digits) ? "CNPJ" : "Contato",
                    MatchValue = x.Name.Contains(term)
                        ? x.Name
                        : x.TradeName != null && x.TradeName.Contains(term)
                            ? x.TradeName
                            : x.Cnpj != null && hasDigits && x.Cnpj.Contains(digits)
                                ? x.Cnpj
                                : _db.Contacts
                                    .Where(contact => !contact.IsDeleted && contact.CompanyId == x.Id && contact.Name.Contains(term))
                                    .Select(contact => contact.Name)
                                    .FirstOrDefault() ?? x.Name,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Company,
                    x.Name,
                    x.Subtitle,
                    "/app/companies/" + x.Id,
                    new[] { new GlobalSearchMatchDto(x.MatchField, x.MatchValue) },
                    x.Rank + 30))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.Contact, Capabilities.ContactsRead, token =>
            (from contact in _db.Contacts.AsNoTracking()
             join company in _db.Companies.AsNoTracking() on contact.CompanyId equals company.Id
             where !contact.IsDeleted &&
                 (contact.Name.Contains(term) ||
                  (contact.Email != null && contact.Email.Contains(term)) ||
                  (contact.Title != null && contact.Title.Contains(term)) ||
                  (hasDigits && contact.Phone != null && contact.Phone.Contains(digits)) ||
                  (hasDigits && contact.WhatsApp != null && contact.WhatsApp.Contains(digits)))
             select new
             {
                 contact.Id,
                 contact.Name,
                 Subtitle = (string?)(contact.Email ?? company.Name),
                 MatchField = contact.Name.Contains(term)
                     ? "Nome"
                     : contact.Email != null && contact.Email.Contains(term) ? "E-mail" : "Telefone",
                 MatchValue = contact.Name.Contains(term) ? contact.Name : contact.Email ?? contact.Phone ?? contact.Name,
                 Rank = contact.Name == term ? 300 : contact.Name.StartsWith(term) ? 220 : contact.Name.Contains(term) ? 140 : 90
             })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Contact,
                    x.Name,
                    x.Subtitle,
                    "/app/contacts/" + x.Id,
                    new[] { new GlobalSearchMatchDto(x.MatchField, x.MatchValue) },
                    x.Rank + 32))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.Opportunity, Capabilities.OpportunitiesRead, token =>
            (from opportunity in _db.Opportunities.AsNoTracking()
             join company in _db.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id
             join contact in _db.Contacts.AsNoTracking() on opportunity.PrimaryContactId equals contact.Id
                 into contactsByOpportunity
             from contact in contactsByOpportunity.DefaultIfEmpty()
             where !opportunity.IsDeleted &&
                 (opportunity.Title.Contains(term) ||
                  company.Name.Contains(term) ||
                  (contact != null && contact.Name.Contains(term)))
             select new
             {
                 opportunity.Id,
                 opportunity.Title,
                 Subtitle = (string?)company.Name,

                 MatchField = opportunity.Title.Contains(term)
                     ? "Titulo"
                     : company.Name.Contains(term) ? "Empresa" : "Contato",
                 MatchValue = opportunity.Title.Contains(term)
                     ? opportunity.Title
                     : company.Name.Contains(term) ? company.Name : contact!.Name,
                 Rank = opportunity.Title == term ? 300 : opportunity.Title.StartsWith(term) ? 220 : opportunity.Title.Contains(term) ? 140 : 90
             })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Title)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Opportunity,
                    x.Title,
                    x.Subtitle,
                    "/app/opportunities/" + x.Id,
                    new[] { new GlobalSearchMatchDto(x.MatchField, x.MatchValue) },
                    x.Rank + 40))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.Estimate, Capabilities.EstimatesRead, token =>
            (from estimate in _db.Estimates.AsNoTracking()
             join opportunity in _db.Opportunities.AsNoTracking()
                 on estimate.OpportunityId equals opportunity.Id
             join company in _db.Companies.AsNoTracking()
                 on opportunity.CompanyId equals company.Id
             where !estimate.IsDeleted && !opportunity.IsDeleted &&
                 (opportunity.Title.Contains(term) || company.Name.Contains(term))
             select new
             {
                 estimate.Id,
                 estimate.Version,
                 opportunity.Title,
                 CompanyName = company.Name,
                 Rank = opportunity.Title == term ? 300 : opportunity.Title.StartsWith(term) ? 220 : opportunity.Title.Contains(term) ? 140 : 90
             })
                .OrderByDescending(x => x.Rank)
                .ThenByDescending(x => x.Version)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Estimate,
                    "Estimativa v" + x.Version,
                    x.Title,
                    "/app/estimates/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Negocio", x.Title) },
                    x.Rank + 18))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.Proposal, Capabilities.ProposalsRead, token =>
            (from proposal in _db.Proposals.AsNoTracking()
             join opportunity in _db.Opportunities.AsNoTracking()
                 on proposal.OpportunityId equals opportunity.Id
             join company in _db.Companies.AsNoTracking()
                 on opportunity.CompanyId equals company.Id
             where !proposal.IsDeleted && !opportunity.IsDeleted &&
                 (opportunity.Title.Contains(term) || company.Name.Contains(term))
             select new
             {
                 proposal.Id,
                 proposal.Version,
                 opportunity.Title,
                 Rank = opportunity.Title == term ? 300 : opportunity.Title.StartsWith(term) ? 220 : opportunity.Title.Contains(term) ? 140 : 90
             })
                .OrderByDescending(x => x.Rank)
                .ThenByDescending(x => x.Version)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.Proposal,
                    "Proposta v" + x.Version,
                    x.Title,
                    "/app/proposals/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Negocio", x.Title) },
                    x.Rank + 20))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.User, Capabilities.UsersRead, token =>
            _db.Users.AsNoTracking()
                .Where(x => x.IsActive && (x.Name.Contains(term) || x.Email.Contains(term)))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Email,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.User,
                    x.Name,
                    x.Email,
                    "/app/users/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Usuario", x.Email) },
                    x.Rank + 35))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.ServiceCatalogItem, Capabilities.CatalogRead, token =>
            _db.ServiceCatalogItems.AsNoTracking()
                .Where(x => x.IsActive &&
                    (x.Name.Contains(term) ||
                     x.Code.Contains(term) ||
                     (x.Tags != null && x.Tags.Contains(term))))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Code,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.ServiceCatalogItem,
                    x.Name,
                    x.Code,
                    "/app/service-catalog/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Catalogo", x.Code) },
                    x.Rank + 15))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.LaborRole, Capabilities.CatalogRead, token =>
            _db.LaborRoles.AsNoTracking()
                .Where(x => x.IsActive &&
                    (x.Name.Contains(term) || (x.Level != null && x.Level.Contains(term))))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Level,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.LaborRole,
                    x.Name,
                    x.Level,
                    "/app/labor-roles/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Papel", x.Name) },
                    x.Rank + 22))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.RateCard, Capabilities.CatalogRead, token =>
            (from rate in _db.RateCardRates.AsNoTracking()
             join role in _db.LaborRoles.AsNoTracking() on rate.LaborRoleId equals role.Id
             where role.Name.Contains(term) || (role.Level != null && role.Level.Contains(term))
             select new
             {
                 rate.Id,
                 RoleName = role.Name,
                 rate.HourlyRate,
                 rate.Currency,
                 rate.ValidFrom,
                 rate.ValidTo,
                 Rank = role.Name == term ? 300 : role.Name.StartsWith(term) ? 220 : role.Name.Contains(term) ? 140 : 90
             })
                .OrderByDescending(x => x.Rank)
                .ThenByDescending(x => x.ValidFrom)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.RateCard,
                    x.RoleName + " — " + x.Currency + " " + x.HourlyRate + "/h",
                    x.ValidTo == null ? "Vigente desde " + x.ValidFrom.Date : "Encerrada",
                    "/app/rate-card/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Papel", x.RoleName) },
                    x.Rank + 16))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.PricingTemplate, Capabilities.CatalogRead, token =>
            _db.PricingTemplates.AsNoTracking()
                .Where(x => x.IsActive && x.Name.Contains(term))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Description,
                    Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90
                })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.PricingTemplate,
                    x.Name,
                    x.Description,
                    "/app/pricing-templates/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Template", x.Name) },
                    x.Rank + 10))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.OpportunityStage, Capabilities.PipelineConfigRead, token =>
            _db.OpportunityStages.AsNoTracking()
                .Where(x => x.Name.Contains(term))
                .Select(x => new { x.Id, x.Name, x.Description, Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90 })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.OpportunityStage,
                    x.Name,
                    x.Description,
                    "/app/opportunity-stages/" + x.Id,
                    new[] { new GlobalSearchMatchDto("Etapa", x.Name) },
                    x.Rank + 24))
                .ToListAsync(token));

        await CollectAsync(GlobalSearchEntityType.OpportunityCategory, Capabilities.PipelineConfigRead, token =>
            _db.OpportunityCategories.AsNoTracking()
                .Where(x => x.Name.Contains(term))
                .Select(x => new { x.Id, x.Name, x.Description, Rank = x.Name == term ? 300 : x.Name.StartsWith(term) ? 220 : x.Name.Contains(term) ? 140 : 90 })
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Name)
                .Take(PerTypeLimit)
                .Select(x => new GlobalSearchHitDto(
                    x.Id,
                    GlobalSearchEntityType.OpportunityCategory,
                    x.Name,
                    x.Description,
                    "/app/reference-catalogs/opportunity-categories",
                    new[] { new GlobalSearchMatchDto("Categoria", x.Name) },
                    x.Rank + 12))
                .ToListAsync(token));

        var items = hits
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .ToList();

        return new GlobalSearchResponseDto(items, skipped);
    }

}
