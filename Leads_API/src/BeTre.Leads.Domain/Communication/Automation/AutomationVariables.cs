namespace BeTre.Leads.Domain.Communication.Automation;

public static class AutomationVariables
{
    public const string ContactName = "contato.nome";
    public const string ContactFirstName = "contato.primeiroNome";
    public const string CompanyName = "empresa.nome";

    public static readonly IReadOnlyList<string> All =
    [
        ContactName,
        ContactFirstName,
        CompanyName,
    ];

    public static string FirstNameOf(string fullName)
    {
        var trimmed = fullName?.Trim() ?? string.Empty;
        var space = trimmed.IndexOf(' ');
        return space > 0 ? trimmed[..space] : trimmed;
    }
}
