using LifeCore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Verifica che la funzionalità Candidature sia disponibile.
/// </summary>
public class CandidatureHealthCheck(
    AppDbContext db) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Candidatura
                .AsNoTracking()
                .Select(c => c.Id)
                .Take(1)
                .ToListAsync(cancellationToken);

            return HealthCheckResult.Healthy(
                "La funzionalità Candidature è disponibile.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "La funzionalità Candidature non è disponibile.",
                ex);
        }
    }
}