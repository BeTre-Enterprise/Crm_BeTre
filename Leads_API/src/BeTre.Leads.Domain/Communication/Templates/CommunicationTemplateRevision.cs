using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication.Templates;

public sealed class CommunicationTemplateRevision
{
    public const int MaxSubjectLength = 200;
    public const int MaxBodyLength = 8000;
    public const int MaxVariables = 20;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TemplateId { get; private set; }

    public int Number { get; private set; }

    public string? Subject { get; private set; }

    public string Body { get; private set; } = default!;

    public string AllowedVariables { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; private set; }

    private CommunicationTemplateRevision() { }

    public static CommunicationTemplateRevision Create(
        Guid templateId,
        int number,
        string? subject,
        string body,
        IReadOnlyCollection<string> allowedVariables,
        Guid? createdByUserId)
    {
        if (number < 1)
            throw new DomainException("A revisao comeca em 1.");

        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("O template precisa de um corpo.");

        if (body.Length > MaxBodyLength)
            throw new DomainException($"O corpo passa de {MaxBodyLength} caracteres.");

        if (subject is { Length: > MaxSubjectLength })
            throw new DomainException($"O assunto passa de {MaxSubjectLength} caracteres.");

        var declared = Normalize(allowedVariables);

        if (declared.Count > MaxVariables)
            throw new DomainException($"Um template declara no maximo {MaxVariables} variaveis.");

        foreach (var name in declared)
        {
            if (!TemplateVariable.IsValidName(name))
                throw new DomainException(
                    $"Nome de variavel invalido: '{name}'. Use letras, digitos e ponto.");
        }

        var referenced = TemplateVariable.Referenced(subject)
            .Concat(TemplateVariable.Referenced(body))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var undeclared = referenced.Where(name => !declared.Contains(name)).ToArray();
        if (undeclared.Length > 0)
            throw new DomainException(
                "O texto usa variaveis que nao foram declaradas: "
                + string.Join(", ", undeclared)
                + ".");

        return new CommunicationTemplateRevision
        {
            Id = Guid.NewGuid(),
            TemplateId = templateId,
            Number = number,
            Subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim(),
            Body = body.Trim(),
            AllowedVariables = string.Join(",", declared),
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = createdByUserId,
        };
    }

    public IReadOnlyList<string> Variables() =>
        AllowedVariables.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static List<string> Normalize(IReadOnlyCollection<string> names) =>
        names
            .Select(name => name?.Trim() ?? string.Empty)
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
