using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Proposals;

public sealed class ProposalSection
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProposalId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Content { get; private set; } = default!;
    public string Type { get; private set; } = "Text";
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ProposalSection() { }

    public static ProposalSection Create(string title, string content, int sortOrder, bool isActive = true, string? type = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("O título da seção é obrigatório.");
        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("O conteúdo da seção é obrigatório.");
        if (sortOrder <= 0)
            throw new DomainException("A ordem da seção deve ser maior que zero.");
        var normalizedType = string.IsNullOrWhiteSpace(type) ? "Text" : type.Trim();
        if (normalizedType is not ("Text" or "List" or "Table" or "RichText"))
            throw new DomainException("Tipo de seção inválido.");

        return new ProposalSection
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Content = content.Trim(),
            Type = normalizedType,
            SortOrder = sortOrder,
            IsActive = isActive
        };
    }
}
