using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Estimates;

public sealed class EstimateOutOfScope
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EstimateId { get; private set; }
    public string Text { get; private set; } = default!;

    private EstimateOutOfScope() { }

    public static EstimateOutOfScope Create(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Text e obrigatorio.");

        return new EstimateOutOfScope
        {
            Id = Guid.NewGuid(),
            Text = text.Trim()
        };
    }
}
