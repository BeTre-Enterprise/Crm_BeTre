namespace BeTre.Leads.Domain.Communication;

public enum CommunicationChannel
{
    Email = 1,
    WhatsApp = 2
}

public enum CommunicationPurpose
{

    CommercialRelationship = 1,

    Transactional = 2
}

public enum CommunicationState
{

    Unknown = 0,

    OptIn = 1,

    OptOut = 2,

    Blocked = 3
}
