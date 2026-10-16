namespace BeTre.Leads.Domain.Leads.Scoring;

public sealed record LeadScoringInput(
    string? SourceCode,
    string? Phone,
    string? Company,
    string? Service,
    string? Subject,
    string? Message,
    decimal? SpamScore,
    DateTime CreatedAtUtc,
    DateTime? LastInteractionAtUtc,
    DateTime NowUtc);

public static class LeadScoringPolicy
{

    public const int Version = 1;

    private const int SourceMax = 20;
    private const int PotentialMax = 20;
    private const int IntentMax = 25;
    private const int FitMax = 15;
    private const int RecencyMax = 10;
    private const int InteractionMax = 10;

    public static LeadScore Evaluate(LeadScoringInput input)
    {
        var components = new List<LeadScoreComponent>
        {
            Source(input),
            Potential(input),
            Intent(input),
            Fit(input),
            Recency(input),
            Interaction(input),
        };

        var total = components.Sum(component => component.Points);
        return new LeadScore(Math.Clamp(total, 0, LeadScore.MaxTotal), components);
    }

    private static LeadScoreComponent Source(LeadScoringInput input)
    {
        var points = Math.Min(LeadSourceWeights.For(input.SourceCode), SourceMax);

        var reason = string.IsNullOrWhiteSpace(input.SourceCode)
            ? "Origem não classificada."
            : points >= 16
                ? $"Origem '{input.SourceCode}': alguém já confiava na empresa antes do contato."
                : points >= 10
                    ? $"Origem '{input.SourceCode}': o lead procurou a empresa."
                    : $"Origem '{input.SourceCode}': diz pouco sobre a intenção por si só.";

        return new LeadScoreComponent("source", points, SourceMax, reason);
    }

    private static LeadScoreComponent Potential(LeadScoringInput input)
    {
        var hasCompany = !string.IsNullOrWhiteSpace(input.Company);
        var points = hasCompany ? PotentialMax : 0;

        return new LeadScoreComponent(
            "potential",
            points,
            PotentialMax,
            hasCompany
                ? $"Empresa informada: '{input.Company!.Trim()}'."
                : "Empresa não informada: não dá para estimar porte.");
    }

    private static LeadScoreComponent Intent(LeadScoringInput input)
    {
        var points = 0;
        var reasons = new List<string>();

        if (!string.IsNullOrWhiteSpace(input.Phone))
        {
            points += 10;
            reasons.Add("telefone informado");
        }

        var message = input.Message?.Trim() ?? string.Empty;
        if (message.Length >= 240)
        {
            points += 15;
            reasons.Add("mensagem detalhada");
        }
        else if (message.Length >= 80)
        {
            points += 10;
            reasons.Add("mensagem com contexto");
        }
        else if (message.Length > 0)
        {
            points += 4;
            reasons.Add("mensagem curta");
        }

        if (input.SpamScore is >= 0.7m)
        {
            points = 0;
            reasons.Clear();
            reasons.Add($"suspeita de spam ({input.SpamScore:0.00})");
        }

        return new LeadScoreComponent(
            "intent",
            Math.Min(points, IntentMax),
            IntentMax,
            reasons.Count == 0 ? "Sem sinais de intenção." : Capitalize(string.Join(", ", reasons)) + ".");
    }

    private static LeadScoreComponent Fit(LeadScoringInput input)
    {
        var points = 0;
        var reasons = new List<string>();

        if (!string.IsNullOrWhiteSpace(input.Service))
        {
            points += 10;
            reasons.Add($"serviço '{input.Service!.Trim()}'");
        }

        if (!string.IsNullOrWhiteSpace(input.Subject))
        {
            points += 5;
            reasons.Add("assunto informado");
        }

        return new LeadScoreComponent(
            "fit",
            Math.Min(points, FitMax),
            FitMax,
            reasons.Count == 0
                ? "Nem serviço nem assunto informados."
                : Capitalize(string.Join(", ", reasons)) + ".");
    }

    private static LeadScoreComponent Recency(LeadScoringInput input)
    {
        var age = input.NowUtc - input.CreatedAtUtc;
        var days = Math.Max(0, age.TotalDays);

        var (points, reason) = days switch
        {
            <= 1 => (RecencyMax, "Chegou nas últimas 24 horas."),
            <= 3 => (8, "Chegou nos últimos 3 dias."),
            <= 7 => (5, "Chegou na última semana."),
            <= 30 => (2, "Chegou no último mês."),
            _ => (0, $"Parado há {(int)days} dias."),
        };

        return new LeadScoreComponent("recency", points, RecencyMax, reason);
    }

    private static LeadScoreComponent Interaction(LeadScoringInput input)
    {
        if (input.LastInteractionAtUtc is null)
            return new LeadScoreComponent("interaction", 0, InteractionMax, "Nenhuma interação registrada.");

        var days = Math.Max(0, (input.NowUtc - input.LastInteractionAtUtc.Value).TotalDays);

        var (points, reason) = days switch
        {
            <= 2 => (InteractionMax, "Interação nos últimos 2 dias."),
            <= 7 => (7, "Interação na última semana."),
            <= 30 => (3, "Interação no último mês."),
            _ => (1, $"Última interação há {(int)days} dias."),
        };

        return new LeadScoreComponent("interaction", points, InteractionMax, reason);
    }

    private static string Capitalize(string value) =>
        value.Length == 0 ? value : char.ToUpperInvariant(value[0]) + value[1..];

    public static int MaxAchievable =>
        SourceMax + PotentialMax + IntentMax + FitMax + RecencyMax + InteractionMax;
}
