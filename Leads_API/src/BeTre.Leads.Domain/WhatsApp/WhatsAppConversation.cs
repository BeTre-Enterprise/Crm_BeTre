namespace BeTre.Leads.Domain.WhatsApp;

/// <summary>
/// Estado de uma conversa de atendimento automatico no WhatsApp. Os dados parciais
/// (nome, empresa, e-mail, necessidade) vivem aqui apenas ate virarem um Lead ou
/// ate a pessoa recusar; depois disso sao apagados.
/// </summary>
public sealed class WhatsAppConversation
{
    public const int MaxPhoneLength = 20;
    public const int MaxNameLength = 120;
    public const int MaxCompanyLength = 120;
    public const int MaxEmailLength = 254;
    public const int MaxNeedLength = 2000;
    public const int MaxConsentVersionLength = 40;

    private WhatsAppConversation()
    {
    }

    public Guid Id { get; private set; }
    public string Phone { get; private set; } = string.Empty;
    public WhatsAppConversationState State { get; private set; }

    public string? Name { get; private set; }
    public string? Company { get; private set; }
    public string? Email { get; private set; }
    public string? Need { get; private set; }

    public string? ConsentVersion { get; private set; }
    public DateTime? ConsentAcceptedAt { get; private set; }

    public Guid? LeadId { get; private set; }

    /// <summary>Assunto escolhido nos botoes (site, sistema, outro).</summary>
    public string? Topic { get; private set; }

    /// <summary>Ultima mensagem do cliente: abre a janela de 24 h para a equipe responder.</summary>
    public DateTime? LastInboundAt { get; private set; }

    /// <summary>Ultimo aviso automatico de "recebemos" depois do encaminhamento.</summary>
    public DateTime? LastAcknowledgedAt { get; private set; }

    /// <summary>Cliente pediu para nao receber mais mensagens depois do encaminhamento.</summary>
    public DateTime? OptedOutAt { get; private set; }

    public static readonly TimeSpan ServiceWindow = TimeSpan.FromHours(24);

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static WhatsAppConversation Start(string phone, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length > MaxPhoneLength)
            throw new ArgumentException("Telefone invalido.", nameof(phone));

        return new WhatsAppConversation
        {
            Id = Guid.NewGuid(),
            Phone = phone,
            State = WhatsAppConversationState.AwaitingConsent,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };
    }

    public void AcceptConsent(string version, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AwaitingConsent);
        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Versao do consentimento e obrigatoria.", nameof(version));

        ConsentVersion = version.Trim();
        ConsentAcceptedAt = nowUtc;
        Move(WhatsAppConversationState.AskingTopic, nowUtc);
    }

    public void SetTopic(string topic, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingTopic);
        if (!WhatsAppTopic.IsKnown(topic))
            throw new ArgumentException("Assunto invalido.", nameof(topic));

        Topic = topic;
        Move(WhatsAppConversationState.AskingName, nowUtc);
    }

    public void DeclineConsent(DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AwaitingConsent);
        Close(nowUtc);
    }

    public void SetName(string name, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingName);
        Name = name.Trim();
        Move(WhatsAppConversationState.AskingCompany, nowUtc);
    }

    public void SetCompany(string company, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingCompany);
        Company = company.Trim();
        Move(WhatsAppConversationState.AskingEmail, nowUtc);
    }

    public void SetEmail(string email, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingEmail);
        Email = email.Trim();
        Move(WhatsAppConversationState.AskingNeed, nowUtc);
    }

    public void SetNeed(string need, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingNeed);
        Need = need.Trim();
        UpdatedAt = nowUtc;
    }

    /// <summary>Recusa ou pedido para parar em qualquer etapa de coleta: apaga os dados parciais.</summary>
    public void Close(DateTime nowUtc)
    {
        if (State == WhatsAppConversationState.HandedOff)
            throw new InvalidOperationException("Conversa ja encaminhada.");

        ClearPersonalData();
        Topic = null;
        ConsentVersion = null;
        ConsentAcceptedAt = null;
        Move(WhatsAppConversationState.Closed, nowUtc);
    }

    public void HandOff(Guid leadId, DateTime nowUtc)
    {
        Require(WhatsAppConversationState.AskingNeed);
        if (Need is null)
            throw new InvalidOperationException("Necessidade nao informada.");

        LeadId = leadId;
        ClearPersonalData();
        Move(WhatsAppConversationState.HandedOff, nowUtc);
    }

    /// <summary>Nova conversa depois de encerrada: volta ao pedido de consentimento.</summary>
    public void Restart(DateTime nowUtc)
    {
        Require(WhatsAppConversationState.Closed);
        LeadId = null;
        Topic = null;
        LastAcknowledgedAt = null;
        OptedOutAt = null;
        Move(WhatsAppConversationState.AwaitingConsent, nowUtc);
    }

    /// <summary>
    /// Toda mensagem do cliente renova a janela de atendimento. Se ele tinha pedido para parar
    /// e voltou a escrever, o contato volta a ser permitido: foi ele quem retomou a conversa.
    /// </summary>
    public void RegisterInbound(DateTime nowUtc)
    {
        LastInboundAt = nowUtc;
        OptedOutAt = null;
        UpdatedAt = nowUtc;
    }

    /// <summary>Pedido para parar depois do encaminhamento: o lead fica, mas a equipe nao envia mais nada.</summary>
    public void OptOut(DateTime nowUtc)
    {
        Require(WhatsAppConversationState.HandedOff);
        OptedOutAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    /// <summary>O aviso "recebemos" sai no maximo uma vez por intervalo.</summary>
    public bool ShouldAcknowledge(DateTime nowUtc, TimeSpan interval)
        => LastAcknowledgedAt is null || nowUtc - LastAcknowledgedAt.Value >= interval;

    public void MarkAcknowledged(DateTime nowUtc)
    {
        LastAcknowledgedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    /// <summary>A equipe pode responder com texto livre ate 24 h depois da ultima mensagem do cliente.</summary>
    public bool IsServiceWindowOpen(DateTime nowUtc)
        => LastInboundAt is not null && nowUtc - LastInboundAt.Value < ServiceWindow;

    public DateTime? ServiceWindowEndsAt => LastInboundAt?.Add(ServiceWindow);

    private void ClearPersonalData()
    {
        Name = null;
        Company = null;
        Email = null;
        Need = null;
        Topic = null;
    }

    private void Move(WhatsAppConversationState next, DateTime nowUtc)
    {
        State = next;
        UpdatedAt = nowUtc;
    }

    private void Require(WhatsAppConversationState expected)
    {
        if (State != expected)
            throw new InvalidOperationException($"Estado invalido: esperado {expected}, atual {State}.");
    }
}
