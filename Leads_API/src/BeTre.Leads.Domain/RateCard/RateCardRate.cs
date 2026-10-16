using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.RateCard;

public sealed class RateCardRate
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid LaborRoleId { get; private set; }
    public decimal HourlyRate { get; private set; }
    public string Currency { get; private set; } = "BRL";
    public DateTime ValidFrom { get; private set; }
    public DateTime? ValidTo { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private RateCardRate() { }

    public static RateCardRate Create(
        Guid laborRoleId,
        decimal hourlyRate,
        string? currency,
        DateTime validFrom,
        DateTime? validTo,
        string? notes)
    {
        var rate = new RateCardRate
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        rate.ApplyData(laborRoleId, hourlyRate, currency, validFrom, validTo, notes);
        return rate;
    }

    public bool HasTakenEffect(DateTime now) => ValidFrom <= now;

    public bool HasEnded(DateTime now) => ValidTo is not null && ValidTo.Value.Date < now.Date;

    public void Update(
        Guid laborRoleId,
        decimal hourlyRate,
        string? currency,
        DateTime validFrom,
        DateTime? validTo,
        string? notes,
        DateTime now)
    {
        if (HasTakenEffect(now))
            EnsureHistorySafe(laborRoleId, hourlyRate, currency, validFrom, validTo, now);

        ApplyData(laborRoleId, hourlyRate, currency, validFrom, validTo, notes);
    }

    public void CloseValidity(DateTime? validTo, string? notes, DateTime now)
    {
        var effective = validTo ?? now;

        if (HasEnded(now))
            throw new DomainException("Esta faixa ja foi encerrada em " + ValidTo!.Value.ToString("yyyy-MM-dd") + ".");

        if (HasTakenEffect(now) && effective.Date < now.Date)
        {
            throw new DomainException(
                "Nao e possivel encerrar uma vigencia no passado: as estimativas montadas no "
                + "intervalo ficariam sem preco de referencia. Encerre a partir de hoje.");
        }

        if (effective < ValidFrom)
            throw new DomainException("ValidTo deve ser maior ou igual a ValidFrom.");

        ValidTo = effective;

        if (!string.IsNullOrWhiteSpace(notes))
            Notes = TrimToNull(notes);
    }

    private void EnsureHistorySafe(
        Guid laborRoleId,
        decimal hourlyRate,
        string? currency,
        DateTime validFrom,
        DateTime? validTo,
        DateTime now)
    {
        if (laborRoleId != LaborRoleId)
            throw new DomainException(FrozenMessage("o papel"));

        if (hourlyRate != HourlyRate)
            throw new DomainException(FrozenMessage("o valor/hora"));

        if (NormalizeCurrency(currency) != Currency)
            throw new DomainException(FrozenMessage("a moeda"));

        if (validFrom != ValidFrom)
            throw new DomainException(FrozenMessage("o inicio da vigencia"));

        if (HasEnded(now))
        {
            if (validTo != ValidTo)
                throw new DomainException(FrozenMessage("o fim da vigencia"));

            return;
        }

        if (validTo is not null && validTo.Value.Date < now.Date)
        {
            throw new DomainException(
                "Nao e possivel encerrar uma vigencia no passado: as estimativas montadas no "
                + "intervalo ficariam sem preco de referencia. Encerre a partir de hoje.");
        }
    }

    private static string FrozenMessage(string field) =>
        $"Esta faixa ja entrou em vigor e {field} nao pode mais ser alterado: ela explica o valor "
        + "de estimativas ja montadas. Encerre a vigencia e cadastre uma faixa nova com o valor novo.";

    private void ApplyData(
        Guid laborRoleId,
        decimal hourlyRate,
        string? currency,
        DateTime validFrom,
        DateTime? validTo,
        string? notes)
    {
        if (laborRoleId == Guid.Empty)
            throw new DomainException("LaborRoleId invalido.");

        if (hourlyRate <= 0)
            throw new DomainException("HourlyRate deve ser maior que zero.");

        if (validFrom == default)
            throw new DomainException("ValidFrom e obrigatorio.");

        if (validTo is not null && validTo.Value < validFrom)
            throw new DomainException("ValidTo deve ser maior ou igual a ValidFrom.");

        LaborRoleId = laborRoleId;
        HourlyRate = hourlyRate;
        Currency = NormalizeCurrency(currency);
        ValidFrom = validFrom;
        ValidTo = validTo;
        Notes = TrimToNull(notes);
    }

    public static string NormalizeCurrency(string? currency)
    {
        return string.IsNullOrWhiteSpace(currency) ? "BRL" : currency.Trim().ToUpperInvariant();
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
