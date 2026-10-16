using BeTre.Leads.Application.Auth;

namespace BeTre.Leads.Tests.Security;

public class ImportantDateAuthorizationTests
{
    private static readonly string[] AllRoles =
    {
        AuthRoles.Admin,
        AuthRoles.GestorComercial,
        AuthRoles.Comercial,
        AuthRoles.Leitura,
    };

    [Fact]
    public void Quem_escreve_contato_tambem_escreve_empresa()
    {
        var contactsOnly = AllRoles
            .Where(role => RoleCapabilityMatrix.Allows(new[] { role }, Capabilities.ContactsWrite))
            .Where(role => !RoleCapabilityMatrix.Allows(new[] { role }, Capabilities.CompaniesWrite))
            .ToArray();

        Assert.True(
            contactsOnly.Length == 0,
            "Papel com `contacts.write` e sem `companies.write`: "
            + string.Join(", ", contactsOnly)
            + ". As rotas de `/api/v1/important-dates/{id}` autorizam por `contacts.write` "
            + "sozinho, entao esse papel passa a poder desativar a data de uma empresa que "
            + "ele nao pode escrever. Resolva o dono da data antes de autorizar, ou exija as "
            + "duas capabilities — nao relaxe este teste.");
    }
}
