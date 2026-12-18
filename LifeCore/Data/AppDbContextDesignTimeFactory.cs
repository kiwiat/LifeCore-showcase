using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LifeCore.Data;

/// <summary>
/// Crea l'<see cref="AppDbContext"/> per gli strumenti EF Core (dotnet ef).
/// Evita di avviare l'intera API: Serilog e gli altri servizi richiedono
/// che il database esista già, mentre le migrations devono poterlo creare
/// da zero (nuovo computer, pipeline CI).
/// </summary>
public class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>
    /// Legge la connection string dagli user-secrets o dalle variabili d'ambiente
    /// (ConnectionStrings__DefaultConnection) e crea il context.
    /// </summary>
    public AppDbContext CreateDbContext(string[] args)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddUserSecrets<AppDbContextDesignTimeFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        string connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection non configurata " +
                "(user-secrets o variabile ConnectionStrings__DefaultConnection).");

        DbContextOptions<AppDbContext> options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

        return new AppDbContext(options);
    }
}
