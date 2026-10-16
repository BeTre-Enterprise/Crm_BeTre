namespace BeTre.Leads.Application.Communication.Delivery;

public enum EmailDeliveryFailure
{

    Transient = 1,

    Permanent = 2,

    Configuration = 3,
}

public sealed class EmailDeliveryException : Exception
{
    public EmailDeliveryException(
        EmailDeliveryFailure failure,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Failure = failure;
    }

    public EmailDeliveryFailure Failure { get; }

    public bool IsRetryable => Failure == EmailDeliveryFailure.Transient;
}
