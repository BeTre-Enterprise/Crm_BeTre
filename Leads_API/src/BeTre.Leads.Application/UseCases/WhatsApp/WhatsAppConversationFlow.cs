using System.Globalization;
using System.Text;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Shared.ValueObjects;
using BeTre.Leads.Domain.WhatsApp;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

public sealed record WhatsAppFlowResult(IReadOnlyList<string> Replies, bool ReadyToCreateLead = false);

/// <summary>
/// Roteiro do robo (v1, sem IA): consentimento, nome, empresa, e-mail e necessidade.
/// Nao faz I/O; altera apenas a conversa recebida.
/// </summary>
public sealed class WhatsAppConversationFlow
{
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

    public WhatsAppFlowResult Greeting() => new(new[] { ConsentPrompt() });

    public WhatsAppFlowResult UnsupportedType() => new(new[]
    {
        "Por enquanto só consigo ler mensagens de texto. Pode escrever a sua resposta?"
    });

    public WhatsAppFlowResult Completed(string name) => new(new[]
    {
        $"Obrigado, {FirstName(name)}! Registramos o seu contato e a equipe da BeTre vai retornar. " +
        "Este atendimento automático termina aqui."
    });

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
            return new WhatsAppFlowResult(new[]
            {
                "Claro! Para a equipe poder retornar, só preciso de mais algumas informações.",
                Question(conversation)
            });
        }

        return conversation.State switch
        {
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
            return new WhatsAppFlowResult(new[] { Question(c) });
        }

        if (No.Contains(normalized))
        {
            c.DeclineConsent(now);
            return new WhatsAppFlowResult(new[]
            {
                "Tudo bem, não registramos nenhum dado. Se mudar de ideia, é só chamar de novo."
            });
        }

        return new WhatsAppFlowResult(new[] { "Não entendi. Posso registrar o seu contato? Responda SIM ou NÃO." });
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
           "Posso registrar o seu contato? Responda SIM ou NÃO.";

    private static string Question(WhatsAppConversation c) => c.State switch
    {
        WhatsAppConversationState.AskingName => "Obrigado! Qual é o seu nome?",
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
