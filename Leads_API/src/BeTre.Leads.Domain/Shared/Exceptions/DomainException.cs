namespace BeTre.Leads.Domain.Shared.Exceptions;

public class DomainException : Exception
{

    public DomainErrorCode? Code { get; }

    public string? PropertyName { get; }

    public DomainException(string message)
        : this(message, code: null, propertyName: null, innerException: null)
    {
    }

    public DomainException(string message, DomainErrorCode? code, string? propertyName = null)
        : this(message, code, propertyName, innerException: null)
    {
    }

    public DomainException(
        string message,
        DomainErrorCode? code,
        string? propertyName,
        Exception? innerException)
        : base(message, innerException)
    {
        Code = code;
        PropertyName = propertyName;
    }
}
