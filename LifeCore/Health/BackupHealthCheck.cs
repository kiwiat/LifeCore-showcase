using LifeCore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Verifica lo stato del backup del database.
/// </summary>
public class BackupHealthCheck(
    AppDbContext db,
    TimeProvider timeProvider) : IHealthCheck
{
    private const string JobId = "database-backup";

    /// <summary>
    /// Verifica che l'ultimo backup sia riuscito
    /// e che non sia eccessivamente vecchio.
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
            var job = await db.BackgroundJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    j => j.Id == JobId,
                    cancellationToken);

            if (job is null)
            {
                return HealthCheckResult.Unhealthy(
                    "Il background job di backup non è configurato.");
            }

            if (!job.IsEnabled)
            {
                return HealthCheckResult.Healthy(
                    "Il backup automatico è disabilitato.");
            }

            var lastExecution = await db.BackgroundJobExecutions
                .AsNoTracking()
                .Where(e =>
                    e.JobId == JobId &&
                    e.Success == true &&
                    e.CompletedAt != null)
                .OrderByDescending(e => e.CompletedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (lastExecution?.CompletedAt is null)
            {
                return HealthCheckResult.Unhealthy(
                    "Non è mai stato completato con successo un backup.");
            }

            var now = timeProvider.GetUtcNow();
            var age = now - lastExecution.CompletedAt.Value;

            if (age > job.Interval)
            {
                return HealthCheckResult.Degraded(
                    $"L'ultimo backup riuscito risale a " +
                    $"{age.TotalHours:F1} ore fa.");
            }

            return HealthCheckResult.Healthy(
                $"Ultimo backup riuscito {age.TotalMinutes:F0} minuti fa.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Errore durante il controllo del backup.",
                ex);
        }
    }
}