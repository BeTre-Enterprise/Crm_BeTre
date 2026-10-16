using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.ImportantDates;

public readonly record struct PartialDate
{
    public int Day { get; }
    public int Month { get; }
    public int? Year { get; }

    private PartialDate(int day, int month, int? year)
    {
        Day = day;
        Month = month;
        Year = year;
    }

    public static PartialDate Create(int day, int month, int? year)
    {
        if (month is < 1 or > 12)
            throw new DomainException("Mes deve estar entre 1 e 12.");

        if (day < 1)
            throw new DomainException("Dia deve ser maior que zero.");

        var reference = year ?? 2024;

        if (year is not null && (year < 1900 || year > DateTime.UtcNow.Year))
            throw new DomainException("Ano fora do intervalo aceito.");

        if (day > DateTime.DaysInMonth(reference, month))
        {
            throw new DomainException(
                year is null
                    ? $"O dia {day:00}/{month:00} nao existe no calendario."
                    : $"O dia {day:00}/{month:00}/{year} nao existe no calendario.");
        }

        return new PartialDate(day, month, year);
    }

    public DateOnly NextOccurrence(DateOnly from)
    {
        var occurrence = InYear(from.Year);
        return occurrence >= from ? occurrence : InYear(from.Year + 1);
    }

    public bool OccursOn(DateOnly day) => InYear(day.Year) == day;

    public DateOnly InYear(int year)
    {
        var lastDay = DateTime.DaysInMonth(year, Month);
        return new DateOnly(year, Month, Math.Min(Day, lastDay));
    }

    public override string ToString() =>
        Year is null ? $"{Day:00}/{Month:00}" : $"{Day:00}/{Month:00}/{Year}";
}
