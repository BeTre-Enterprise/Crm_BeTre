using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Proposals.Sharing;

public sealed class ProposalShareLink
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ProposalId { get; private set; }

    public string TokenHash { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }

    public int ViewCount { get; private set; }
    public DateTime? LastViewedAt { get; private set; }

    public ProposalShareDecision? Decision { get; private set; }
    public DateTime? DecidedAt { get; private set; }

    public string? DecidedByName { get; private set; }
    public string? DecidedByEmail { get; private set; }
    public string? DecisionComment { get; private set; }

    private ProposalShareLink() { }

    public static ProposalShareLink Create(
        Guid proposalId,
        string tokenHash,
        DateTime expiresAt,
        Guid? createdByUserId,
        DateTime now)
    {
        if (proposalId == Guid.Empty)
            throw new DomainException("ProposalId e obrigatorio.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("TokenHash e obrigatorio.");

        if (expiresAt <= now)
            throw new DomainException("A validade do link precisa estar no futuro.");

        return new ProposalShareLink
        {
            ProposalId = proposalId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedByUserId = createdByUserId,
            CreatedAt = now
        };
    }

    public bool IsOpen(DateTime now) => RevokedAt is null && ExpiresAt > now;

    public bool IsDecided => Decision is not null;

    public void Revoke(string? reason, DateTime now)
    {
        if (RevokedAt is not null)
            return;

        RevokedAt = now;
        RevokedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    public void RegisterView(DateTime now)
    {
        ViewCount++;
        LastViewedAt = now;
    }

    public void RegisterDecision(
        ProposalShareDecision decision,
        string name,
        string email,
        string? comment,
        DateTime now)
    {
        if (IsDecided)
            throw new DomainException("Esta proposta ja foi respondida por este link.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Informe seu nome para registrar a decisao.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Informe seu e-mail para registrar a decisao.");

        Decision = decision;
        DecidedAt = now;
        DecidedByName = name.Trim();
        DecidedByEmail = email.Trim().ToLowerInvariant();
        DecisionComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
    }
}
