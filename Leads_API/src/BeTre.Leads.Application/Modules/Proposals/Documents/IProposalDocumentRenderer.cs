namespace BeTre.Leads.Application.Modules.Proposals.Documents;

public interface IProposalDocumentRenderer
{

    string RenderHtml(ProposalDocumentSnapshot snapshot);

    byte[] RenderPdf(ProposalDocumentSnapshot snapshot);

    string RenderEmailBody(ProposalDocumentSnapshot snapshot);

    string FileName(int version, string source, DateTime generatedAt);
}
