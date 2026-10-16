using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Shared.ValueObjects;

public sealed class Email
{

    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Email é obrigatório.");

        var normalized = value.Trim().ToLowerInvariant();

        if (!IsValid(normalized))
            throw new DomainException("Email em formato inválido.");

        return new Email(normalized);
    }

    private static bool IsValid(string value)
    {
        if (value.Length > 254)
            return false;

        if (value.Contains(' '))
            return false;

        var atIndex = value.IndexOf('@');
        if (atIndex <= 0 || atIndex == value.Length - 1)
            return false;

        var localPart = value[..atIndex];
        var domainPart = value[(atIndex + 1)..];

        if (localPart.Length == 0 || domainPart.Length == 0)
            return false;

        if (!domainPart.Contains('.'))
            return false;

        if (domainPart.StartsWith('.') || domainPart.EndsWith('.') ||
            domainPart.StartsWith('-') || domainPart.EndsWith('-'))
            return false;

        if (domainPart.Contains(".."))
            return false;

        return true;
    }

    public override string ToString() => Value;
}
