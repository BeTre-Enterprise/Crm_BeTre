using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BeTre.Leads.Infrastructure.Persistence;

public sealed class LeadsDbContextFactory : IDesignTimeDbContextFactory<LeadsDbContext>
{
    public LeadsDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=127.0.0.1;Port=5432;Database=crm_betre;Username=crm_betre;Password=crm_betre";

        var options = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql(connection)
            .Options;

        return new LeadsDbContext(options);
    }
}
