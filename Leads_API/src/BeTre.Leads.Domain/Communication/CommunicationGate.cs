namespace BeTre.Leads.Domain.Communication;

public enum CommunicationDenialReason
{
    None = 0,

    OptedOut = 1,

    Blocked = 2,

    NoConsent = 3,

    ChannelBlocked = 4
}

public readonly record struct CommunicationDecision(bool Allowed, CommunicationDenialReason Reason)
{
    public static CommunicationDecision Allow() => new(true, CommunicationDenialReason.None);

    public static CommunicationDecision Deny(CommunicationDenialReason reason) => new(false, reason);
}

public static class CommunicationGate
{

    public static CommunicationDecision CanSend(
        CommunicationState? channelState,
        CommunicationState purposeState,
        CommunicationPurpose purpose)
    {

        if (channelState is CommunicationState.Blocked)
            return CommunicationDecision.Deny(CommunicationDenialReason.ChannelBlocked);

        if (purposeState is CommunicationState.Blocked)
            return CommunicationDecision.Deny(CommunicationDenialReason.Blocked);

        if (channelState is CommunicationState.OptOut && purpose == CommunicationPurpose.CommercialRelationship)
            return CommunicationDecision.Deny(CommunicationDenialReason.OptedOut);

        if (purposeState is CommunicationState.OptOut && purpose == CommunicationPurpose.CommercialRelationship)
            return CommunicationDecision.Deny(CommunicationDenialReason.OptedOut);

        if (purpose == CommunicationPurpose.Transactional)
        {
            return purposeState is CommunicationState.OptOut
                ? CommunicationDecision.Deny(CommunicationDenialReason.OptedOut)
                : CommunicationDecision.Allow();
        }

        return purposeState is CommunicationState.OptIn
            ? CommunicationDecision.Allow()
            : CommunicationDecision.Deny(CommunicationDenialReason.NoConsent);
    }
}
