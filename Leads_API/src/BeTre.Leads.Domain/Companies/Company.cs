using BeTre.Leads.Domain.Deduplication;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Companies;

public sealed class Company
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public string? TradeName { get; private set; }
    public string? Cnpj { get; private set; }
    public string? Website { get; private set; }
    public string? Industry { get; private set; }
    public string? SizeRange { get; private set; }
    public string? Notes { get; private set; }
    public Guid? OwnerUserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public bool IsArchived { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public string? NormalizedName { get; private set; }
    public string? NormalizedTradeName { get; private set; }
    public string? NormalizedDomain { get; private set; }

    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private Company() { }

    public static Company Create(
        string name,
        string? tradeName,
        string? cnpj,
        string? website,
        string? industry,
        string? sizeRange,
        string? notes,
        Guid? ownerUserId)
    {
        var company = new Company
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        company.ApplyData(name, tradeName, cnpj, website, industry, sizeRange, notes, ownerUserId);
        return company;
    }

    public void Update(
        string name,
        string? tradeName,
        string? cnpj,
        string? website,
        string? industry,
        string? sizeRange,
        string? notes,
        Guid? ownerUserId)
    {
        ApplyData(name, tradeName, cnpj, website, industry, sizeRange, notes, ownerUserId);
        Touch();
    }

    public void Archive()
    {
        if (IsArchived)
            return;

        IsArchived = true;
        Touch();
    }

    public void Unarchive()
    {
        if (!IsArchived)
            return;

        IsArchived = false;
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

    private void ApplyData(
        string name,
        string? tradeName,
        string? cnpj,
        string? website,
        string? industry,
        string? sizeRange,
        string? notes,
        Guid? ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name é obrigatório.");

        if (ownerUserId == Guid.Empty)
            throw new DomainException("OwnerUserId inválido.");

        Name = name.Trim();
        TradeName = TrimToNull(tradeName);
        Cnpj = NormalizeCnpj(cnpj);
        Website = TrimToNull(website);
        Industry = TrimToNull(industry);
        SizeRange = TrimToNull(sizeRange);
        Notes = TrimToNull(notes);
        OwnerUserId = ownerUserId;

        NormalizedName = DuplicateNormalizer.Text(Name);
        NormalizedTradeName = DuplicateNormalizer.Text(TradeName);
        NormalizedDomain = DuplicateNormalizer.DomainOf(Website);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static string? NormalizeCnpj(string? cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
            return null;

        var digits = new string(cnpj.Where(char.IsDigit).ToArray());
        if (!IsValidCnpjDigits(digits))
            throw new DomainException("CNPJ inválido.");

        return digits;
    }

    public static bool IsValidCnpj(string? cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
            return true;

        var digits = new string(cnpj.Where(char.IsDigit).ToArray());
        return IsValidCnpjDigits(digits);
    }

    private static bool IsValidCnpjDigits(string digits)
    {
        if (digits.Length != 14)
            return false;

        if (digits.Distinct().Count() == 1)
            return false;

        var firstWeights = new[] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        var secondWeights = new[] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

        return CalculateDigit(digits, firstWeights) == digits[12] - '0' &&
               CalculateDigit(digits, secondWeights) == digits[13] - '0';
    }

    private static int CalculateDigit(string digits, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
            sum += (digits[i] - '0') * weights[i];

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
