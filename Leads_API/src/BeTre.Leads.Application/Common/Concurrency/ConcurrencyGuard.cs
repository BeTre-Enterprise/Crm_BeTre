using BeTre.Leads.Application.Common.Errors;

namespace BeTre.Leads.Application.Common.Concurrency;

public static class ConcurrencyGuard
{
    public static void EnsureMatches(byte[]? expectedRowVersion, byte[] currentRowVersion)
    {
        if (expectedRowVersion is null || expectedRowVersion.Length == 0)
            return;

        if (currentRowVersion.Length == 0 || !expectedRowVersion.SequenceEqual(currentRowVersion))
            throw new ConflictException("Registro alterado por outro processo.", "concurrency_conflict");
    }
}
