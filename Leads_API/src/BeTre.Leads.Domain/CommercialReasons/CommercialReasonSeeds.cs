namespace BeTre.Leads.Domain.CommercialReasons;

public sealed record CommercialReasonSeed(
    string Code,
    string Name,
    string? Description,
    int SortOrder,
    IReadOnlyList<string> LegacyAliases);

public static class CommercialReasonSeeds
{
    public const string FallbackCode = "outro";

    public const string ProposalRejectedCode = "proposta-recusada";

    public static IReadOnlyList<CommercialReasonSeed> Loss { get; } =
    [
        new("preco", "Preço", "Valor acima do que o cliente aceitou pagar.", 10,
            ["preco", "preco-alto", "valor", "valor-alto", "caro", "achou-caro", "custo"]),
        new("concorrente", "Concorrente", "Cliente fechou com outro fornecedor.", 20,
            ["concorrente", "concorrencia", "outro-fornecedor", "perdeu-para"]),
        new("sem-orcamento", "Sem orçamento", "Cliente nao tinha verba aprovada.", 30,
            ["sem-orcamento", "sem-verba", "orcamento", "budget", "sem-budget"]),
        new("timing", "Timing", "Projeto adiado para outro momento.", 40,
            ["timing", "momento", "adiado", "adiamento", "prazo", "depois"]),
        new("sem-fit", "Sem fit", "Necessidade fora do que a BeTre entrega.", 50,
            ["sem-fit", "fit", "fora-do-escopo", "nao-atendemos", "escopo"]),
        new("prioridade-alterada", "Prioridade alterada", "Cliente mudou a prioridade interna.", 60,
            ["prioridade-alterada", "prioridade", "mudou-prioridade", "repriorizado"]),
        new("sem-retorno", "Sem retorno", "Cliente parou de responder.", 70,
            ["sem-retorno", "sem-resposta", "nao-respondeu", "sumiu", "abandonou"]),
        new(ProposalRejectedCode, "Proposta recusada", "Cliente recusou a proposta enviada.", 80,
            ["proposta-recusada", "recusou", "recusada", "rejeitou", "rejeitada", "nao-aprovou"]),
        new(FallbackCode, "Outro", "Motivo que ainda nao tem classificacao propria.", 999,
            ["outro", "outros", "nao-informado", "n-a", "na"]),
    ];

    public static IReadOnlyList<CommercialReasonSeed> Disqualification { get; } =
    [
        new("sem-fit", "Sem fit", "Demanda fora do que a BeTre entrega.", 10,
            ["sem-fit", "fit", "fora-do-escopo", "nao-atendemos", "escopo"]),
        new("sem-orcamento", "Sem orçamento", "Sem verba para o tipo de projeto.", 20,
            ["sem-orcamento", "sem-verba", "orcamento", "budget"]),
        new("sem-retorno", "Sem retorno", "Nao respondeu as tentativas de contato.", 30,
            ["sem-retorno", "sem-resposta", "nao-respondeu", "sumiu", "nao-atende"]),
        new("contato-invalido", "Contato inválido", "Telefone ou e-mail inexistente.", 40,
            ["contato-invalido", "email-invalido", "telefone-invalido", "dado-invalido", "invalido"]),
        new("spam", "Spam", "Envio automatizado ou conteudo sem relacao comercial.", 50,
            ["spam", "bot", "lixo", "teste", "robo"]),
        new("duplicado", "Duplicado", "Ja existe registro do mesmo contato.", 60,
            ["duplicado", "duplicidade", "repetido", "ja-existe"]),
        new("concorrente", "Concorrente", "Contato de concorrente, nao de cliente.", 70,
            ["concorrente", "concorrencia"]),
        new("timing", "Timing", "Interesse futuro, sem demanda agora.", 80,
            ["timing", "momento", "futuro", "depois"]),
        new(FallbackCode, "Outro", "Motivo que ainda nao tem classificacao propria.", 999,
            ["outro", "outros", "nao-informado", "n-a", "na"]),
    ];

    public const string LossCatalog = "loss";
    public const string DisqualificationCatalog = "disqualification";

    public static Guid IdFor(string catalog, string code)
    {
        var bytes = System.Security.Cryptography.MD5.HashData(
            System.Text.Encoding.UTF8.GetBytes($"commercial-reason:{catalog}:{code}"));

        return new Guid(bytes);
    }
}
