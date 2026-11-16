using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Monetra.Infra.Context;

/// <summary>
/// Usado só pelas ferramentas do EF (migrations add / database update / bundle).
/// A connection string vem da variável de ambiente MONETRA_DB_MIGRATOR; para gerar migrations não precisa de conexão.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MONETRA_DB_MIGRATOR")
                               ?? "Host=localhost;Database=postgres;Username=postgres";

        var builder = new DbContextOptionsBuilder<AppDbContext>();
        AppDbContext.Configure(builder, connectionString);
        return new AppDbContext(builder.Options);
    }
}
