using System.Globalization;
using System.Text;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Shared.ValueObjects;
using BeTre.Leads.Domain.WhatsApp;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>
/// Respostas do robo. Quando Buttons vem preenchido, a ultima resposta sai com botoes de resposta rapida.
/// </summary>
public sealed record WhatsAppFlowResult(
    IReadOnlyList<string> Replies,
    bool ReadyToCreateLead = false,
    IReadOnlyList<WhatsAppButton>? Buttons = null);

/// <summary>
/// Roteiro do robo (v2, sem IA): consentimento e assunto por botoes; nome, empresa, e-mail e necessidade
/// por texto. Nao faz I/O; altera apenas a conversa recebida.
/// </summary>
public sealed class WhatsAppConversationFlow
{
    public static readonly IReadOnlyList<WhatsAppButton> ConsentButtons = new[]
    {
        new WhatsAppButton("sim", "Sim, pode registrar"),
        new WhatsAppButton("nao", "Não, obrigado")
    };

    public static readonly IReadOnlyList<WhatsAppButton> TopicButtons = new[]
    {
        new WhatsAppButton(WhatsAppTopic.Website, "Site para empresa"),
        new WhatsAppButton(WhatsAppTopic.System, "Sistema/automação"),
        new WhatsAppButton(WhatsAppTopic.Other, "Outro assunto")
    };

    private static readonly HashSet<string> Yes = new(StringComparer.Ordinal)
        { "sim", "s", "pode", "ok", "claro", "aceito", "concordo", "pode sim", "autorizo", "yes" };

    private static readonly HashSet<string> No = new(StringComparer.Ordinal)
        { "nao", "n", "nao aceito", "nao autorizo", "parar", "pare", "sair", "cancelar", "stop", "no" };

    private static readonly HashSet<string> Stop = new(StringComparer.Ordinal)
        { "parar", "pare", "sair", "cancelar", "stop" };

    private static readonly string[] HumanWords =
        { "atendente", "humano", "pessoa", "falar com alguem", "falar com uma pessoa" };

    private readonly WhatsAppBotSettings _settings;

    public WhatsAppConversationFlow(WhatsAppBotSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public WhatsAppFlowResult Greeting() => new(new[] { ConsentPrompt() }, Buttons: ConsentButtons);

    public WhatsAppFlowResult UnsupportedType() => new(new[]
    {
        "Por enquanto só consigo ler mensagens de texto. Pode escrever a sua resposta?"
    });

    public WhatsAppFlowResult Completed(string name) => new(new[]
    {
        $"Obrigado, {FirstName(name)}! Registramos o seu contato e uma pessoa da equipe da BeTre vai continuar " +
        "a conversa por aqui. Se quiser acrescentar algo, é só escrever."
    });

    /// <summary>Aviso depois do encaminhamento, no maximo a cada 12 h.</summary>
    public static string HandOffAcknowledgement()
        => "Recebemos a sua mensagem. Uma pessoa da equipe responde por aqui em horário comercial.";

    public static string OptOutConfirmation()
        => "Pronto, não vamos mais enviar mensagens por aqui. Se quiser falar com a gente de novo, é só escrever.";

    public static bool IsStopRequest(string? rawText) => Stop.Contains(Normalize(Clean(rawText)));

    public WhatsAppFlowResult Advance(WhatsAppConversation conversation, string? rawText, DateTime nowUtc)
    {
        var text = Clean(rawText);
        var normalized = Normalize(text);

        if (conversation.State == WhatsAppConversationState.AwaitingConsent)
            return AdvanceConsent(conversation, normalized, nowUtc);

        if (Stop.Contains(normalized))
        {
            conversation.Close(nowUtc);
            return new WhatsAppFlowResult(new[]
            {
                "Tudo bem, não registramos nenhum dado. Se precisar de algo, é só chamar de novo."
            });
        }

        if (AsksForHuman(normalized))
        {
            return new WhatsAppFlowResult(
                new[]
                {
                    "Claro! Para a equipe poder retornar, só preciso de mais algumas informações.",
                    Question(conversation)
                },
                Buttons: ButtonsFor(conversation));
        }

        return conversation.State switch
        {
            WhatsAppConversationState.AskingTopic => AdvanceTopic(conversation, normalized, nowUtc),
            WhatsAppConversationState.AskingName => AdvanceName(conversation, text, nowUtc),
            WhatsAppConversationState.AskingCompany => AdvanceCompany(conversation, text, nowUtc),
            WhatsAppConversationState.AskingEmail => AdvanceEmail(conversation, text, nowUtc),
            WhatsAppConversationState.AskingNeed => AdvanceNeed(conversation, text, nowUtc),
            _ => new WhatsAppFlowResult(Array.Empty<string>())
        };
    }

    private WhatsAppFlowResult AdvanceConsent(WhatsAppConversation c, string normalized, DateTime now)
    {
        if (Yes.Contains(normalized))
        {
            c.AcceptConsent(_settings.ConsentVersion, now);
            return new WhatsAppFlowResult(new[] { Question(c) }, Buttons: TopicButtons);
        }

        if (No.Contains(normalized))
        {
            c.DeclineConsent(now);
            return new WhatsAppFlowResult(new[]
            {
                "Tudo bem, não registramos nenhum dado. Se mudar de ideia, é só chamar de novo."
            });
        }

        return new WhatsAppFlowResult(
            new[] { "Não entendi. Posso registrar o seu contato? Toque em um botão ou responda SIM ou NÃO." },
            Buttons: ConsentButtons);
    }

    private static WhatsAppFlowResult AdvanceTopic(WhatsAppConversation c, string normalized, DateTime now)
    {
        var topic = normalized switch
        {
            WhatsAppTopic.Website or WhatsAppTopic.System or WhatsAppTopic.Other => normalized,
            _ when normalized.Contains("site", StringComparison.Ordinal) => WhatsAppTopic.Website,
            _ when normalized.Contains("sistema", StringComparison.Ordinal)
                   || normalized.Contains("automa", StringComparison.Ordinal) => WhatsAppTopic.System,
            _ when normalized.Contains("outro", StringComparison.Ordinal) => WhatsAppTopic.Other,
            _ => null
        };

        if (topic is null)
        {
            return new WhatsAppFlowResult(
                new[] { "Não entendi. Escolha uma das opções abaixo, por favor." },
                Buttons: TopicButtons);
        }

        c.SetTopic(topic, now);
        return new WhatsAppFlowResult(new[] { Question(c) });
    }

    private static WhatsAppFlowResult AdvanceName(WhatsAppConversation c, string text, DateTime now)
    {
        if (text.Length < 2 || text.Length > WhatsAppConversation.MaxNameLength || !text.Any(char.IsLetter))
            return new WhatsAppFlowResult(new[] { "Não consegui entender o nome. Pode escrever o seu nome?" });

        c.SetName(text, now);
        return new WhatsAppFlowResult(new[] { Question(c) });
    }

    private static WhatsAppFlowResult AdvanceCompany(WhatsAppConversation c, string text, DateTime now)
    {
        if (text.Length < 1 || text.Length > WhatsAppConversation.MaxCompanyLength)
            return new WhatsAppFlowResult(new[]
            {
                "Pode escrever o nome da sua empresa em até 120 caracteres? Se não tiver, escreva \"não tenho\"."
            });

        c.SetCompany(text, now);
        return new WhatsAppFlowResult(new[] { Question(c) });
    }

    private static WhatsAppFlowResult AdvanceEmail(WhatsAppConversation c, string text, DateTime now)
    {
        if (!IsValidEmail(text))
            return new WhatsAppFlowResult(new[]
            {
                "Esse e-mail não parece válido. Pode escrever de novo, por exemplo nome@empresa.com.br?"
            });

        c.SetEmail(text, now);
        return new WhatsAppFlowResult(new[] { Question(c) });
    }

    private static WhatsAppFlowResult AdvanceNeed(WhatsAppConversation c, string text, DateTime now)
    {
        if (text.Length < 3 || text.Length > WhatsAppConversation.MaxNeedLength)
            return new WhatsAppFlowResult(new[]
            {
                "Pode descrever com um pouco mais de detalhe o que você precisa?"
            });

        c.SetNeed(text, now);
        return new WhatsAppFlowResult(Array.Empty<string>(), ReadyToCreateLead: true);
    }

    private string ConsentPrompt()
        => "Olá! Você falou com a BeTre. Este é um atendimento automático; uma pessoa da equipe continua a conversa depois. " +
           "Para retornarmos, precisamos registrar o seu nome, a sua empresa, o seu e-mail e o que você precisa. " +
           $"Aviso de privacidade: {_settings.PrivacyNoticeUrl} " +
           "Posso registrar o seu contato? Toque em um botão ou responda SIM ou NÃO.";

    private static IReadOnlyList<WhatsAppButton>? ButtonsFor(WhatsAppConversation c)
        => c.State == WhatsAppConversationState.AskingTopic ? TopicButtons : null;

    private static string Question(WhatsAppConversation c) => c.State switch
    {
        WhatsAppConversationState.AskingTopic => "Obrigado! Sobre o que você quer falar?",
        WhatsAppConversationState.AskingName => "Anotado! Qual é o seu nome?",
        WhatsAppConversationState.AskingCompany => $"Prazer, {FirstName(c.Name)}! Qual é o nome da sua empresa?",
        WhatsAppConversationState.AskingEmail => "Qual é o seu e-mail para contato?",
        WhatsAppConversationState.AskingNeed => "Por último: o que você precisa ou quer resolver?",
        _ => string.Empty
    };

    private static bool AsksForHuman(string normalized)
        => HumanWords.Any(w => normalized == w || normalized.Contains(w, StringComparison.Ordinal));

    private static bool IsValidEmail(string text)
    {
        if (text.Length is < 5 or > WhatsAppConversation.MaxEmailLength || text.Contains(' '))
            return false;

        try
        {
            _ = Email.Create(text);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    private static string FirstName(string? name)
    {
        var first = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrEmpty(first) ? "tudo bem" : first;
    }

    private static string Clean(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return string.Empty;

        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (ch is '\n' or '\r' or '\t')
                sb.Append(' ');
            else if (!char.IsControl(ch))
                sb.Append(ch);
        }

        return sb.ToString().Trim();
    }

    private static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }

        return sb.ToString().Trim().TrimEnd('.', '!', '?', ',').Trim();
    }
}
