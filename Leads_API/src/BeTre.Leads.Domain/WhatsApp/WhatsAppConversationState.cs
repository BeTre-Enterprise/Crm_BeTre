namespace BeTre.Leads.Domain.WhatsApp;

public enum WhatsAppConversationState
{
    AwaitingConsent = 0,
    AskingName = 1,
    AskingCompany = 2,
    AskingEmail = 3,
    AskingNeed = 4,
    HandedOff = 5,
    Closed = 6,
    AskingTopic = 7
}
