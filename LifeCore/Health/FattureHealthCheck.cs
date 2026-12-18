using LifeCore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Verifica che la funzionalità Fatture sia disponibile.
/// </summary>
public class FattureHealthCheck(
    AppDbContext db) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Fatture
                .AsNoTracking()
                .Select(f => f.Id)
                .Take(1)
                .ToListAsync(cancellationToken);

            return HealthCheckResult.Healthy(
                "La funzionalità Fatture è disponibile.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "La funzionalità Fatture non è disponibile.",
                ex);
        }
    }
}