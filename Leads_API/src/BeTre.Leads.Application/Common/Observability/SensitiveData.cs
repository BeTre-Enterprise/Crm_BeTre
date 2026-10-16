namespace BeTre.Leads.Application.Common.Observability;

public static class SensitiveData
{
    public const string Placeholder = "[redacted]";

    private static readonly string[] SecretFragments =
    [
        "password", "senha", "secret", "token", "authorization", "apikey", "api_key",
        "clientsecret", "client_secret", "connectionstring", "connection_string",
        "refresh", "captcha", "hash", "signature", "credential",
    ];

    private static readonly string[] PersonalFragments =
    [
        "email", "cpf", "cnpj", "phone", "telefone", "celular", "documento",
    ];

    public static bool IsSecret(string fieldName) => Matches(fieldName, SecretFragments);

    public static bool IsPersonal(string fieldName) => Matches(fieldName, PersonalFragments);

    public static bool ShouldRedact(string fieldName) => IsSecret(fieldName) || IsPersonal(fieldName);

    public static string? Redact(string fieldName, string? value) =>
        value is null || !ShouldRedact(fieldName) ? value : Placeholder;

    private static bool Matches(string fieldName, IReadOnlyList<string> fragments)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
            return false;

        foreach (var fragment in fragments)
        {
            if (fieldName.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
