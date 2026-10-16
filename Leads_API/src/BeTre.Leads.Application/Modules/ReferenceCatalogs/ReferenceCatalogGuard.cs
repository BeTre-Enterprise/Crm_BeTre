using BeTre.Leads.Application.Common.Errors;
using FluentValidation;
using BeTre.Leads.Domain.Shared.Lifecycle;

namespace BeTre.Leads.Application.Modules.ReferenceCatalogs;

public sealed record ReferenceUsage(string Dependency, int Count);

public static class ReferenceCatalogGuard
{

    public static void EnsurePolicyAllowsDelete(string aggregate)
    {
        if (LifecyclePolicy.Allows(aggregate, LifecycleOperation.HardDelete))
            return;

        var rule = LifecyclePolicy.For(aggregate);
        throw new ConflictException(
            $"Este cadastro nao pode ser excluido. {rule.Rationale}",
            "lifecycle_forbidden");
    }

    public static void EnsureNotFallback(bool isFallback, string catalogLabel)
    {
        if (!isFallback)
            return;

        throw new ConflictException(
            $"O registro de fallback de {catalogLabel} nao pode ser excluido: as migrations de "
            + "classificacao dependem dele para nao perder o texto original. Inative-o se ele "
            + "nao deve mais ser oferecido.",
            "reference_is_fallback");
    }

    public static string RequireReason(string? reason)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new ValidationException("Informe o motivo da exclusao.");

        return trimmed.Length > 500 ? trimmed[..500] : trimmed;
    }

    public static void EnsureUnused(IReadOnlyCollection<ReferenceUsage> usages)
    {
        var blocking = usages.Where(usage => usage.Count > 0).ToArray();
        if (blocking.Length == 0)
            return;

        var detail = string.Join("; ", blocking.Select(usage => $"{usage.Count} em {usage.Dependency}"));
        throw new ConflictException(
            $"Este cadastro esta em uso e nao pode ser excluido ({detail}). "
            + "Inative-o para parar de oferece-lo em registros novos sem alterar o historico.",
            "reference_in_use");
    }
}
