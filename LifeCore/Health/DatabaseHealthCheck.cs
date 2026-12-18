using LifeCore.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Verifica che il database applicativo sia raggiungibile.
/// </summary>
public class DatabaseHealthCheck(
    AppDbContext db) : IHealthCheck
{
    /// <summary>
    /// Esegue il controllo di salute del database.
    /// </summary>
    /// <param name="context">Contesto del controllo.</param>
    /// <param name="cancellationToken">
    /// Token per annullare l'operazione.
    /// </param>
    /// <returns>Risultato del controllo.</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var isHealthy = await db.Database
                .CanConnectAsync(cancellationToken);

            return isHealthy
                ? HealthCheckResult.Healthy(
                    "Database raggiungibile.")
                : HealthCheckResult.Unhealthy(
                    "Database non raggiungibile.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Errore durante il controllo del database.",
                ex);
        }
    }
}