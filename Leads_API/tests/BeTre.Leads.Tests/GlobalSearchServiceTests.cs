using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.RateCard;
using BeTre.Leads.Infrastructure.Modules.GlobalSearch;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Tests;

public sealed class GlobalSearchServiceTests
{
    private static GlobalSearchScope ScopeWith(params string[] capabilities) =>
        new(new HashSet<string>(capabilities, StringComparer.Ordinal));

    private static readonly GlobalSearchScope FullScope =
        new(Capabilities.All.ToHashSet(StringComparer.Ordinal));

    private static async Task<(LeadsDbContext Db, User User, Company Company, Contact Contact, Opportunity Opportunity)>
        SeedAsync()
    {
        var db = CreateDbContext();
        var user = User.Create("Allan BeTre", "allan@betre.com.br", "hash");
        var company = Company.Create(
            "ONIUM Engenharia",
            tradeName: null,
            cnpj: null,
            website: null,
            industry: null,
            sizeRange: null,
            notes: null,
            ownerUserId: user.Id);
        var contact = Contact.Create(
            company.Id,
            "Allan Jones",
            "allan.jones@onium.com.br",
            phone: null,
            whatsApp: null,
            title: null,
            isPrimary: true,
            notes: null,
            ownerUserId: user.Id);
        var stage = OpportunityStage.Create("Prospecção", 1);
        var opportunity = Opportunity.Create(
            "Realidade aumentada",
            company.Id,
            contact.Id,
            user.Id,
            stage.Id,
            expectedValue: 10_000m,
            probability: 0.5m,
            expectedCloseDate: null);

        db.AddRange(user, company, contact, stage, opportunity);
        await db.SaveChangesAsync();

        return (db, user, company, contact, opportunity);
    }

    [Fact]
    public async Task Encontra_o_registro_direto_e_o_relacionado_em_ordem()
    {
        var (db, user, company, contact, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Allan", 15, FullScope), default);

        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.User && item.Id == user.Id);
        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.Contact && item.Id == contact.Id);

        var companyHit = Assert.Single(
            result.Items,
            item => item.EntityType == GlobalSearchEntityType.Company && item.Id == company.Id);
        var match = Assert.Single(companyHit.Matches);
        Assert.Equal("Contato", match.Field);
        Assert.Equal("Allan Jones", match.Value);
    }

    [Fact]
    public async Task Quem_nao_pode_ver_usuarios_nao_encontra_usuarios()
    {

        var (db, user, _, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db).SearchAsync(
            new GlobalSearchRequest("Allan", 15, ScopeWith(Capabilities.ContactsRead)),
            default);

        Assert.DoesNotContain(result.Items, item => item.EntityType == GlobalSearchEntityType.User);
        Assert.DoesNotContain(result.Items, item => item.Id == user.Id);

        Assert.Contains(GlobalSearchEntityType.User, result.SkippedForPermission);
    }

    [Fact]
    public async Task Quem_nao_pode_ver_o_catalogo_nao_encontra_precos()
    {
        var (db, _, _, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db).SearchAsync(
            new GlobalSearchRequest("Allan", 15, ScopeWith(Capabilities.CompaniesRead)),
            default);

        Assert.Contains(GlobalSearchEntityType.ServiceCatalogItem, result.SkippedForPermission);
        Assert.Contains(GlobalSearchEntityType.LaborRole, result.SkippedForPermission);
        Assert.Contains(GlobalSearchEntityType.PricingTemplate, result.SkippedForPermission);
        Assert.Contains(GlobalSearchEntityType.RateCard, result.SkippedForPermission);
    }

    [Fact]
    public async Task Sem_nenhuma_capability_a_busca_nao_devolve_nada()
    {
        var (db, _, _, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Allan", 15, GlobalSearchScope.Empty), default);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task A_empresa_nao_e_encontrada_pelo_contato_quando_o_contato_e_invisivel()
    {

        var (db, _, company, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db).SearchAsync(
            new GlobalSearchRequest("Allan", 15, ScopeWith(Capabilities.CompaniesRead)),
            default);

        Assert.DoesNotContain(result.Items, item => item.Id == company.Id);
    }

    [Fact]
    public async Task Um_tipo_com_muitos_resultados_nao_enterra_os_outros()
    {

        var db = CreateDbContext();
        await using var _db = db;

        var owner = User.Create("Dono", "dono@betre.com.br", "hash");
        var company = Company.Create("Silva Participações", null, null, null, null, null, null, owner.Id);
        var stage = OpportunityStage.Create("Prospecção", 1);
        db.AddRange(owner, company, stage);

        for (var index = 0; index < 12; index++)
        {
            db.Add(Contact.Create(
                company.Id, $"Silva {index:00}", $"silva{index}@cliente.com",
                null, null, null, false, null, owner.Id));
        }

        db.Add(Opportunity.Create(
            "Silva — expansão", company.Id, null, owner.Id, stage.Id, 1000m, 0.5m, null));

        await db.SaveChangesAsync();

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Silva", 15, FullScope), default);

        Assert.True(result.Items.Count(item => item.EntityType == GlobalSearchEntityType.Contact) <= 5);
        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.Opportunity);
    }

    [Fact]
    public async Task Match_exato_vem_antes_do_parcial()
    {
        var db = CreateDbContext();
        await using var _db = db;

        var owner = User.Create("Dono", "dono@betre.com.br", "hash");
        db.Add(owner);
        db.Add(Company.Create("Acme", null, null, null, null, null, null, owner.Id));
        db.Add(Company.Create("Acme Serviços Digitais", null, null, null, null, null, null, owner.Id));
        await db.SaveChangesAsync();

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Acme", 15, ScopeWith(Capabilities.CompaniesRead)), default);

        var companies = result.Items
            .Where(item => item.EntityType == GlobalSearchEntityType.Company)
            .ToList();

        Assert.Equal("Acme", companies.First().Title);
    }

    [Fact]
    public async Task O_resultado_diz_para_onde_ir()
    {

        var (db, _, company, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("ONIUM", 15, FullScope), default);

        var hit = Assert.Single(result.Items, item => item.Id == company.Id);
        Assert.Equal($"/app/companies/{company.Id}", hit.ActionUrl);
    }

    [Fact]
    public async Task O_preco_da_hora_e_encontrado_pelo_papel_e_nao_se_confunde_com_ele()
    {
        var db = CreateDbContext();
        await using var _db = db;

        var role = LaborRole.Create("Desenvolvedor", "Pleno", null);
        var rate = RateCardRate.Create(role.Id, 180m, "BRL", new DateTime(2026, 1, 1), null, null);
        db.AddRange(role, rate);
        await db.SaveChangesAsync();

        var result = await new GlobalSearchService(db).SearchAsync(
            new GlobalSearchRequest("Desenvolvedor", 15, ScopeWith(Capabilities.CatalogRead)),
            default);

        var roleHit = Assert.Single(result.Items, item => item.EntityType == GlobalSearchEntityType.LaborRole);
        var rateHit = Assert.Single(result.Items, item => item.EntityType == GlobalSearchEntityType.RateCard);

        Assert.NotEqual(roleHit.Title, rateHit.Title);
        Assert.Contains("180", rateHit.Title);
        Assert.Equal($"/app/rate-card/{rate.Id}", rateHit.ActionUrl);
    }

    [Fact]
    public async Task A_rota_do_resultado_existe_no_Web()
    {

        var db = CreateDbContext();
        await using var _db = db;

        var user = User.Create("Allan BeTre", "allan@betre.com.br", "hash");
        var stage = OpportunityStage.Create("Allan etapa", 1);
        var category = OpportunityCategory.Create("Allan categoria", null);
        db.AddRange(user, stage, category);
        await db.SaveChangesAsync();

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Allan", 15, FullScope), default);

        Assert.Equal(
            $"/app/users/{user.Id}",
            Assert.Single(result.Items, item => item.EntityType == GlobalSearchEntityType.User).ActionUrl);
        Assert.Equal(
            $"/app/opportunity-stages/{stage.Id}",
            Assert.Single(result.Items, item => item.EntityType == GlobalSearchEntityType.OpportunityStage).ActionUrl);
        Assert.Equal(
            "/app/reference-catalogs/opportunity-categories",
            Assert.Single(result.Items, item => item.EntityType == GlobalSearchEntityType.OpportunityCategory).ActionUrl);
    }

    [Fact]
    public async Task Termo_curto_demais_nao_consulta_nada()
    {
        var (db, _, _, _, _) = await SeedAsync();
        await using var _db = db;

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("a", 15, FullScope), default);

        Assert.Empty(result.Items);
        Assert.Empty(result.SkippedForPermission);
    }

    [Fact]
    public async Task Volume_representativo_nao_estoura_a_resposta_nem_materializa_entidade()
    {

        var databaseName = Guid.NewGuid().ToString();
        var owner = User.Create("Dono", "dono@betre.com.br", "hash");
        var stage = OpportunityStage.Create("Prospeccao", 1);

        await using (var seed = CreateDbContext(databaseName))
        {
            seed.AddRange(owner, stage);

            for (var index = 0; index < 400; index++)
            {
                var company = Company.Create(
                    $"Silva Participacoes {index:000}", null, null, null, null, null, null, owner.Id);
                seed.Add(company);
                seed.Add(Contact.Create(
                    company.Id, $"Silva Contato {index:000}", $"silva{index}@cliente.com",
                    null, null, null, false, null, owner.Id));
                seed.Add(Opportunity.Create(
                    $"Silva — negocio {index:000}", company.Id, null, owner.Id, stage.Id, 1000m, 0.5m, null));
            }

            await seed.SaveChangesAsync();
        }

        await using var db = CreateDbContext(databaseName);

        var result = await new GlobalSearchService(db)
            .SearchAsync(new GlobalSearchRequest("Silva", 15, FullScope), default);

        Assert.True(result.Items.Count <= 15);

        foreach (var group in result.Items.GroupBy(item => item.EntityType))
            Assert.True(group.Count() <= 5, $"{group.Key} devolveu {group.Count()} resultados");

        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.Company);
        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.Contact);
        Assert.Contains(result.Items, item => item.EntityType == GlobalSearchEntityType.Opportunity);

        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Telefone_e_encontrado_sem_a_mascara_do_cadastro()
    {

        var db = CreateDbContext(Guid.NewGuid().ToString());
        await using var _db = db;

        var owner = User.Create("Dono", "dono@betre.com.br", "hash");
        var company = Company.Create("ONIUM", null, null, null, null, null, null, owner.Id);
        var contact = Contact.Create(
            company.Id, "Allan Jones", "allan@onium.com.br",
            phone: "11988887777", whatsApp: null, title: null, isPrimary: true, notes: null,
            ownerUserId: owner.Id);
        db.AddRange(owner, company, contact);
        await db.SaveChangesAsync();

        var result = await new GlobalSearchService(db).SearchAsync(
            new GlobalSearchRequest("(11) 98888-7777", 15, ScopeWith(Capabilities.ContactsRead)),
            default);

        Assert.Contains(result.Items, item => item.Id == contact.Id);
    }

    private static LeadsDbContext CreateDbContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;
        return new LeadsDbContext(options);
    }
}
