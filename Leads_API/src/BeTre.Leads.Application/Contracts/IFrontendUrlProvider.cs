namespace BeTre.Leads.Application.Contracts;

public interface IFrontendUrlProvider
{
    string LoginUrl { get; }
    string BuildResetPasswordUrl(string token);

    string BuildProposalShareUrl(string token);
}
