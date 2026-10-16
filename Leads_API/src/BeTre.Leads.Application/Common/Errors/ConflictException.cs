namespace BeTre.Leads.Application.Common.Errors;

public sealed class ConflictException : Exception
{
    public ConflictException(string message, string code = "conflict")
        : base(message)
    {
        Code = code;
    }

    public ConflictException(string message, string code, Exception innerException)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
