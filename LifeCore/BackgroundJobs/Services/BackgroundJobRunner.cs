using LifeCore.BackgroundJobs.DatabaseBackup.Services;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Services;

namespace LifeCore.BackgroundJobs.Services;

/// <summary>
/// Esegue manualmente un background job registrato.
/// </summary>
/// <param name="timeProvider">
/// Provider utilizzato per ottenere data e ora correnti.
/// </param>
/// <param name="scopeFactory">
/// Factory utilizzata per creare lo scope dei servizi del job.
/// </param>
/// <param name="jobRegistry">
/// Registro dello stato dei background job.
/// </param>
/// <param name="executionService">
/// Servizio utilizzato per salvare lo storico delle esecuzioni.
/// </param>
/// <param name="logger">
/// Logger utilizzato per registrare eventuali errori.
/// </param>
public class BackgroundJobRunner(
    TimeProvider timeProvider,
    IServiceScopeFactory scopeFactory,
    IBackgroundJobRegistry jobRegistry,
    IBackgroundJobExecutionService executionService,
    DatabaseBackupService databaseBackupService,
    ILogger<BackgroundJobRunner> logger) : IBackgroundJobRunner
{
    /// <summary>
    /// Job che si possono avviare a mano.
    /// </summary>
    private static readonly string[] JobSupportati = ["log-cleanup", "database-backup", "ricorrenze"];

    /// <summary>
    /// Esegue manualmente il background job richiesto.
    /// </summary>
    /// <param name="jobId">
    /// Identificativo del background job da eseguire.
    /// </param>
    /// <param name="ct">
    /// Token per annullare l'operazione.
    /// </param>
    public async Task RunAsync(
        string jobId,
        CancellationToken ct)
    {
        // L'id arriva dalla richiesta HTTP: da qui in poi si usa la costante dell'elenco,
        // così nei log e nei messaggi non finisce mai testo scelto dal chiamante (log forging).
        var job = Array.Find(JobSupportati, id => id == jobId)
            ?? throw new InvalidOperationException("Il background job richiesto non è supportato.");

        if (!jobRegistry.TryStart(job))
        {
            throw new InvalidOperationException(
                $"Il background job '{job}' è già in esecuzione.");
        }

        var startedAt = timeProvider.GetUtcNow();
        var executionId = 0;

        try
        {
            executionId = await executionService.StartAsync(
                job,
                startedAt,
                true,
                ct);

            using var scope = scopeFactory.CreateScope();

            switch (job)
            {
                case "log-cleanup":
                {
                    var cleanupService = scope.ServiceProvider
                        .GetRequiredService<LogCleanupService>();

                    await cleanupService.PulisciLogAsync(ct);

                    break;
                }
                
                case "database-backup":
                    await databaseBackupService.BackupAsync("app", ct);
                    break;

                case "ricorrenze":
                    await scope.ServiceProvider
                        .GetRequiredService<RicorrenzeService>()
                        .GeneraAsync(ct);
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Il background job '{job}' non è supportato.");
            }

            var completedAt = timeProvider.GetUtcNow();

            var durationMs =
                (long)(completedAt - startedAt).TotalMilliseconds;

            var nextRunAt = timeProvider.GetUtcNow()
                .AddMinutes(1);

            jobRegistry.MarkCompleted(
                job,
                completedAt,
                durationMs,
                nextRunAt);

            await executionService.CompleteAsync(
                executionId,
                completedAt,
                durationMs,
                ct);
        }
        catch (Exception ex)
        {
            var completedAt = timeProvider.GetUtcNow();

            var durationMs =
                (long)(completedAt - startedAt).TotalMilliseconds;

            var nextRunAt = timeProvider.GetUtcNow()
                .AddMinutes(1);

            jobRegistry.MarkFailed(
                job,
                completedAt,
                durationMs,
                nextRunAt,
                ex.Message);

            if (executionId > 0)
            {
                await executionService.FailAsync(
                    executionId,
                    completedAt,
                    durationMs,
                    ex.Message,
                    ct);
            }

            logger.LogError(
                ex,
                "Errore durante l'esecuzione manuale del background job {JobId}.",
                job);

            throw;
        }
        finally
        {
            jobRegistry.Release(job);
        }
    }
}