using System.Net.Mail;
using System.Text.Json;
using BeTre.Leads.Domain.Deduplication;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Contacts;

public sealed class Contact
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CompanyId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Email { get; private set; }
    public string? AdditionalEmailsJson { get; private set; }
    public string? Phone { get; private set; }
    public string? WhatsApp { get; private set; }
    public string? Title { get; private set; }
    public bool IsPrimary { get; private set; }
    public string? Notes { get; private set; }
    public Guid? OwnerUserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    public string? NormalizedName { get; private set; }
    public string? NormalizedEmail { get; private set; }
    public string? NormalizedPhone { get; private set; }
    public string? NormalizedWhatsApp { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Contact() { }

    public static Contact Create(
        Guid companyId,
        string name,
        string? email,
        string? phone,
        string? whatsApp,
        string? title,
        bool isPrimary,
        string? notes,
        Guid? ownerUserId)
    {
        return Create(
            companyId,
            name,
            email,
            additionalEmails: null,
            phone,
            whatsApp,
            title,
            isPrimary,
            notes,
            ownerUserId);
    }

    public static Contact Create(
        Guid companyId,
        string name,
        string? email,
        IReadOnlyCollection<string>? additionalEmails,
        string? phone,
        string? whatsApp,
        string? title,
        bool isPrimary,
        string? notes,
        Guid? ownerUserId)
    {
        var contact = new Contact
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        contact.ApplyData(companyId, name, email, additionalEmails, phone, whatsApp, title, isPrimary, notes, ownerUserId);
        return contact;
    }

    public void Update(
        Guid companyId,
        string name,
        string? email,
        string? phone,
        string? whatsApp,
        string? title,
        bool isPrimary,
        string? notes,
        Guid? ownerUserId)
    {
        Update(
            companyId,
            name,
            email,
            additionalEmails: null,
            phone,
            whatsApp,
            title,
            isPrimary,
            notes,
            ownerUserId);
    }

    public void Update(
        Guid companyId,
        string name,
        string? email,
        IReadOnlyCollection<string>? additionalEmails,
        string? phone,
        string? whatsApp,
        string? title,
        bool isPrimary,
        string? notes,
        Guid? ownerUserId)
    {
        ApplyData(companyId, name, email, additionalEmails, phone, whatsApp, title, isPrimary, notes, ownerUserId);
        Touch();
    }

    public void RemovePrimary()
    {
        if (!IsPrimary)
            return;

        IsPrimary = false;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public void AnonymizePersonalData()
    {
        Name = "Anonimizado";
        Email = $"anon-{Id:N}@anonymous.invalid";
        AdditionalEmailsJson = null;
        Phone = null;
        WhatsApp = null;
        RefreshDuplicateKeys();
        Title = null;
        Notes = null;
        Touch();
    }

    private void ApplyData(
        Guid companyId,
        string name,
        string? email,
        IReadOnlyCollection<string>? additionalEmails,
        string? phone,
        string? whatsApp,
        string? title,
        bool isPrimary,
        string? notes,
        Guid? ownerUserId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("CompanyId é obrigatório.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name é obrigatório.");

        if (ownerUserId == Guid.Empty)
            throw new DomainException("OwnerUserId inválido.");

        CompanyId = companyId;
        Name = name.Trim();
        Email = NormalizeEmail(email);
        AdditionalEmailsJson = SerializeAdditionalEmails(additionalEmails, Email);
        Phone = TrimToNull(phone);
        WhatsApp = TrimToNull(whatsApp);
        Title = TrimToNull(title);
        IsPrimary = isPrimary;
        Notes = TrimToNull(notes);
        OwnerUserId = ownerUserId;

        RefreshDuplicateKeys();
    }

    private void RefreshDuplicateKeys()
    {
        NormalizedName = DuplicateNormalizer.Text(Name);
        NormalizedEmail = DuplicateNormalizer.Email(Email);
        NormalizedPhone = DuplicateNormalizer.Phone(Phone);
        NormalizedWhatsApp = DuplicateNormalizer.Phone(WhatsApp);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalized = email.Trim().ToLowerInvariant();
        if (!IsValidEmail(normalized))
            throw new DomainException("Email inválido.");

        return normalized;
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true;

        try
        {
            var address = new MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public IReadOnlyList<string> GetAdditionalEmails()
    {
        if (string.IsNullOrWhiteSpace(AdditionalEmailsJson))
            return Array.Empty<string>();

        return JsonSerializer.Deserialize<string[]>(AdditionalEmailsJson) ?? Array.Empty<string>();
    }

    private static string? SerializeAdditionalEmails(
        IReadOnlyCollection<string>? additionalEmails,
        string? primaryEmail)
    {
        var normalized = (additionalEmails ?? Array.Empty<string>())
            .Select(NormalizeEmail)
            .Where(email => email is not null)
            .Cast<string>()
            .Where(email => !string.Equals(email, primaryEmail, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return normalized.Length == 0 ? null : JsonSerializer.Serialize(normalized);
    }
}
