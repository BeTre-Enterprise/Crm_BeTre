using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Deduplication.Dtos;

public sealed record LeadIdentity(
    Guid? ExcludeId,
    string? Email,
    string? Phone,
    string? Name,
    string? Company)
{
    public static LeadIdentity Of(Lead lead) =>
        new(lead.Id, lead.Email.Value, lead.Phone, lead.Name, lead.Company);
}

public sealed record CompanyIdentity(
    Guid? ExcludeId,
    string? Cnpj,
    string? Name,
    string? TradeName,
    string? Website)
{
    public static CompanyIdentity Of(Company company) =>
        new(company.Id, company.Cnpj, company.Name, company.TradeName, company.Website);
}

public sealed record ContactIdentity(
    Guid? ExcludeId,
    Guid CompanyId,
    string? Email,
    string? Phone,
    string? WhatsApp,
    string? Name)
{
    public static ContactIdentity Of(Contact contact) =>
        new(contact.Id, contact.CompanyId, contact.Email, contact.Phone, contact.WhatsApp, contact.Name);
}
