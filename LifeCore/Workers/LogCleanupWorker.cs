using System.Diagnostics;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Services;

namespace LifeCore.Workers;

/// <summary>
/// Esegue periodicamente la pulizia dei log applicativi obsoleti.
/// </summary>
public class LogCleanupWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<LogCleanupWorker> logger,
    TimeProvider timeProvider,
    IBackgroundJobRegistry jobRegistry) : BackgroundService
{
    public const string JobId = "log-cleanup";

    /// <summary>
    /// Avvia l'esecuzione periodica della pulizia dei log.
    /// </summary>
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var job = jobRegistry.GetAll()
            .Single(j => j.Id == JobId);

        using var timer = new PeriodicTimer(
            job.Interval,
            timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!job.IsEnabled)
            {
                continue;
            }

            if (!jobRegistry.TryStart(JobId))
            {
                continue;
            }

            var startedAt = timeProvider.GetUtcNow();
            var stopwatch = Stopwatch.StartNew();
            var executionId = 0;

            jobRegistry.MarkStarted(
                JobId,
                startedAt);

            try
            {
                using var scope = scopeFactory.CreateScope();

                var cleanupService = scope.ServiceProvider
                    .GetRequiredService<LogCleanupService>();

                var executionService = scope.ServiceProvider
                    .GetRequiredService<IBackgroundJobExecutionService>();

                executionId = await executionService.StartAsync(
                    JobId,
                    startedAt,
                    false,
                    stoppingToken);

                await cleanupService.PulisciLogAsync(
                    stoppingToken);

                stopwatch.Stop();

                var completedAt = timeProvider.GetUtcNow();
                var durationMs = stopwatch.ElapsedMilliseconds;
                var nextExecution = completedAt.Add(job.Interval);

                await executionService.CompleteAsync(
                    executionId,
                    completedAt,
                    durationMs,
                    stoppingToken);

                jobRegistry.MarkCompleted(
                    JobId,
                    completedAt,
                    durationMs,
                    nextExecution);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                var completedAt = timeProvider.GetUtcNow();
                var durationMs = stopwatch.ElapsedMilliseconds;
                var nextExecution = completedAt.Add(job.Interval);

                if (executionId != 0)
                {
                    try
                    {
                        using var scope = scopeFactory.CreateScope();

                        var executionService = scope.ServiceProvider
                            .GetRequiredService<IBackgroundJobExecutionService>();

                        await executionService.FailAsync(
                            executionId,
                            completedAt,
                            durationMs,
                            ex.Message,
                            stoppingToken);
                    }
                    catch (Exception persistenceException)
                    {
                        logger.LogError(
                            persistenceException,
                            "Errore durante la registrazione del fallimento del background job {JobId}.",
                            JobId);
                    }
                }

                jobRegistry.MarkFailed(
                    JobId,
                    completedAt,
                    durationMs,
                    nextExecution,
                    ex.Message);

                logger.LogError(
                    ex,
                    "Errore durante la pulizia dei log.");
            }
        }
    }
}