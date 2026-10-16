using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.ImportantDates;

public sealed class ImportantDate
{
    public const int MaxLabelLength = 80;

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid? ContactId { get; private set; }

    public Guid? CompanyId { get; private set; }

    public ImportantDateType Type { get; private set; }

    public int Day { get; private set; }
    public int Month { get; private set; }

    public int? Year { get; private set; }

    public string? Label { get; private set; }

    public string? Source { get; private set; }

    public bool IsActive { get; private set; } = true;

    public Guid? CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private ImportantDate() { }

    public static ImportantDate ForContact(
        Guid contactId,
        ImportantDateType type,
        PartialDate date,
        string? label,
        string? source,
        Guid? createdByUserId)
    {
        if (contactId == Guid.Empty)
            throw new DomainException("ContactId e obrigatorio.");

        if (type == ImportantDateType.CompanyAnniversary)
            throw new DomainException("Aniversario de empresa pertence a uma empresa, nao a um contato.");

        var record = Build(type, date, label, source, createdByUserId);
        record.ContactId = contactId;
        return record;
    }

    public static ImportantDate ForCompany(
        Guid companyId,
        ImportantDateType type,
        PartialDate date,
        string? label,
        string? source,
        Guid? createdByUserId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("CompanyId e obrigatorio.");

        if (type == ImportantDateType.PersonBirthday)
            throw new DomainException("Aniversario pessoal pertence a um contato, nao a uma empresa.");

        var record = Build(type, date, label, source, createdByUserId);
        record.CompanyId = companyId;
        return record;
    }

    public bool IsPersonalData => Type == ImportantDateType.PersonBirthday || ContactId is not null;

    public PartialDate Date => PartialDate.Create(Day, Month, Year);

    public void Update(PartialDate date, string? label, string? source)
    {
        Apply(date, Type, label, source);
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        if (IsActive) return;
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Anonymize()
    {
        Day = 1;
        Month = 1;
        Year = null;
        Label = null;
        Source = null;
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    private static ImportantDate Build(
        ImportantDateType type,
        PartialDate date,
        string? label,
        string? source,
        Guid? createdByUserId)
    {
        var record = new ImportantDate
        {
            Id = Guid.NewGuid(),
            CreatedByUserId = createdByUserId == Guid.Empty ? null : createdByUserId,
            CreatedAt = DateTime.UtcNow
        };

        record.Apply(date, type, label, source);
        return record;
    }

    private void Apply(PartialDate date, ImportantDateType type, string? label, string? source)
    {
        var trimmedLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim();

        if (type == ImportantDateType.Other && trimmedLabel is null)
            throw new DomainException("Uma data do tipo `Other` precisa de rotulo.");

        if (type != ImportantDateType.Other && trimmedLabel is not null)
            throw new DomainException("Rotulo so e aceito em datas do tipo `Other`.");

        if (trimmedLabel is { Length: > MaxLabelLength })
            throw new DomainException($"Rotulo deve ter no maximo {MaxLabelLength} caracteres.");

        Type = type;
        Day = date.Day;
        Month = date.Month;
        Year = date.Year;
        Label = trimmedLabel;
        Source = string.IsNullOrWhiteSpace(source) ? null : source.Trim();
    }
}
