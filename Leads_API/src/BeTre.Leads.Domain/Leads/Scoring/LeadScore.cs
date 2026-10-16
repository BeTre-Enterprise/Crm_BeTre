namespace BeTre.Leads.Domain.Leads.Scoring;

public sealed record LeadScoreComponent(
    string Component,
    int Points,
    int MaxPoints,
    string Reason);

public sealed record LeadScore(int Total, IReadOnlyList<LeadScoreComponent> Components)
{

    public const int MaxTotal = 100;
}
