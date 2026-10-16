namespace BeTre.Leads.Domain.CommercialSources;

public sealed record CommercialSourceSeed(
    string Code,
    string Name,
    string? Description,
    int SortOrder,
    IReadOnlyList<string> LegacyAliases)
{

    public const string FallbackCode = "outro";

    public static IReadOnlyList<CommercialSourceSeed> All { get; } =
    [
        new("site", "Site", "Formulario do site institucional.", 10, ["site", "website", "formulario", "form", "landing-page", "site-institucional"]),
        new("inbound", "Inbound", "Conteudo, busca organica e campanhas de atracao.", 20, ["inbound", "organico", "google", "busca", "seo", "blog"]),
        new("indicacao", "Indicacao", "Cliente ou parceiro que indicou.", 30, ["indicacao", "indicado", "referral", "referencia"]),
        new("conectapr", "ConectaPR", "Programa ConectaPR.", 40, ["conectapr", "conecta-pr", "conecta"]),
        new("evento", "Evento", "Feira, palestra ou evento presencial.", 50, ["evento", "feira", "palestra", "workshop", "congresso"]),
        new("whatsapp", "WhatsApp", "Contato iniciado por WhatsApp.", 60, ["whatsapp", "wpp", "zap"]),
        new("linkedin", "LinkedIn", "Prospeccao ou contato via LinkedIn.", 70, ["linkedin"]),
        new("instagram", "Instagram", "Contato vindo do Instagram.", 80, ["instagram", "insta", "ig"]),
        new("outbound", "Outbound", "Prospeccao ativa do time comercial.", 90, ["outbound", "prospeccao", "cold-call", "cold-mail", "ativo"]),
        new("email", "E-mail", "Contato direto por e-mail.", 100, ["email", "e-mail", "mail"]),
        new("parceiro", "Parceiro", "Encaminhado por parceiro comercial.", 110, ["parceiro", "partner", "canal"]),
        new("cliente", "Cliente atual", "Nova demanda de cliente ja atendido.", 120, ["cliente", "cliente-atual", "base", "upsell", "cross-sell"]),
        new("networking", "Networking", "Relacionamento e rede pessoal.", 130, ["networking", "rede", "contato-pessoal"]),
        new(FallbackCode, "Outro", "Origem que ainda nao tem classificacao propria.", 999, ["outro", "outros", "nao-informado", "n-a", "na"]),
    ];
}
