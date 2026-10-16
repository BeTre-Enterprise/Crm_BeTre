namespace BeTre.Leads.Application.UseCases.CreateLead;

public sealed class CaptchaValidationException : Exception
{
    public CaptchaValidationException()
        : base("Falha na validação do captcha.")
    {
    }

    public CaptchaValidationException(string message)
        : base(message)
    {
    }

    public CaptchaValidationException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
