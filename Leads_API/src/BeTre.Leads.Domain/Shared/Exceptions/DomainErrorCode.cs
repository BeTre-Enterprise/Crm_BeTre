namespace BeTre.Leads.Domain.Shared.Exceptions;

public enum DomainErrorCode
{

    Unknown = 0,

    LeadNameRequired,

    LeadMessageRequired,

    LeadEmailRequired,

    LeadCaptchaProviderRequired,

    LeadSpamScoreOutOfRange,

    LeadInvalidStatusTransition,

    EmailRequired,

    EmailInvalidFormat,

    ConsentCannotRevokeNotAccepted
}
