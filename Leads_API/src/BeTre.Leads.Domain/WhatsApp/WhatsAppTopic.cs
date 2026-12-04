namespace BeTre.Leads.Domain.WhatsApp;

/// <summary>Assunto escolhido pelo cliente no inicio da conversa (botoes do WhatsApp).</summary>
public static class WhatsAppTopic
{
    public const int MaxLength = 40;

    public const string Website = "site";
    public const string System = "sistema";
    public const string Other = "outro";

    public static bool IsKnown(string? topic)
        => topic is Website or System or Other;

    public static string Label(string? topic) => topic switch
    {
        Website => "Site para empresa",
        System => "Sistema ou automação",
        Other => "Outro assunto",
        _ => "Não informado"
    };
}
