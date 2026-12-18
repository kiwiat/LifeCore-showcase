using LifeCore.BackgroundJobs.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Verifica lo stato dei background job registrati.
/// </summary>
public class BackgroundJobsHealthCheck(
    IBackgroundJobRegistry registry) : IHealthCheck
{
    /// <summary>
    /// Esegue il controllo dello stato dei background job.
    /// </summary>
    /// <param name="context">Contesto del controllo.</param>
    /// <param name="cancellationToken">
    /// Token per annullare l'operazione.
    /// </param>
    /// <returns>Risultato del controllo.</returns>
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var jobs = registry.GetAll();

        if (jobs.Count == 0)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy(
                    "Nessun background job registrato."));
        }

        var failedJobs = jobs
            .Where(job => !string.IsNullOrWhiteSpace(job.LastError))
            .ToList();

        if (failedJobs.Count > 0)
        {
            var jobNames = string.Join(
                ", ",
                failedJobs.Select(job => job.Name));

            return Task.FromResult(
                HealthCheckResult.Degraded(
                    $"Background job con errori: {jobNames}."));
        }

        return Task.FromResult(
            HealthCheckResult.Healthy(
                $"{jobs.Count} background job registrati."));
    }
}