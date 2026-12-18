using LifeCore.Data;
using LifeCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.Services;

/// <summary>
/// Gestisce la configurazione persistente dei background job.
/// </summary>
/// <param name="db">Context del database applicativo.</param>
public class BackgroundJobConfigurationService(
    AppDbContext db)
{
    /// <summary>
    /// Abilita l'esecuzione automatica del background job.
    /// </summary>
    /// <param name="jobId">Identificativo del job.</param>
    /// <param name="ct">Token di cancellazione.</param>
    public async Task EnableAsync(
        string jobId,
        CancellationToken ct = default)
    {
        var job = await GetJobAsync(jobId, ct);

        job.IsEnabled = true;

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Disabilita l'esecuzione automatica del background job.
    /// </summary>
    /// <param name="jobId">Identificativo del job.</param>
    /// <param name="ct">Token di cancellazione.</param>
    public async Task DisableAsync(
        string jobId,
        CancellationToken ct = default)
    {
        var job = await GetJobAsync(jobId, ct);

        job.IsEnabled = false;

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Recupera la configurazione persistente di un background job.
    /// </summary>
    /// <param name="jobId">Identificativo del job.</param>
    /// <param name="ct">Token di cancellazione.</param>
    /// <returns>Configurazione del job.</returns>
    private async Task<BackgroundJob> GetJobAsync(
        string jobId,
        CancellationToken ct)
    {
        var job = await db.BackgroundJobs
            .FirstOrDefaultAsync(
                j => j.Id == jobId,
                ct);

        if (job is null)
        {
            throw new InvalidOperationException(
                $"Il background job '{jobId}' non è configurato.");
        }

        return job;
    }
}