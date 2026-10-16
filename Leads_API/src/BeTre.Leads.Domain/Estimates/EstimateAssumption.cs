using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Estimates;

public sealed class EstimateAssumption
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EstimateId { get; private set; }
    public string Text { get; private set; } = default!;

    private EstimateAssumption() { }

    public static EstimateAssumption Create(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Text e obrigatorio.");

        return new EstimateAssumption
        {
            Id = Guid.NewGuid(),
            Text = text.Trim()
        };
    }
}
