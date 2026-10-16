using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BeTre.Leads.Infrastructure.Persistence.Configurations;

internal static class PostgresMapping
{
    public const string UtcNow = "(now() AT TIME ZONE 'utc')";

    public static PropertyBuilder<byte[]> MapRowVersion(this PropertyBuilder<byte[]> property) =>
        property.IsConcurrencyToken().HasColumnType("bytea").IsRequired();
}
