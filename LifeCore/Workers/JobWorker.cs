using System.Diagnostics;
using LifeCore.BackgroundJobs;
using LifeCore.BackgroundJobs.Interfaces;

namespace LifeCore.Workers;

/// <summary>
/// Base dei job automatici che partono subito all'avvio e poi a intervalli:
/// l'applicazione non è sempre accesa, quindi il lavoro arretrato va recuperato appena possibile.
/// Registra ogni esecuzione nello storico e nello stato del job.
/// </summary>
public abstract class JobWorker(
    string jobId,
    IServiceScopeFactory scopeFactory,
    ILogger logger,
    TimeProvider timeProvider,
    IBackgroundJobRegistry jobRegistry) : BackgroundService
{
    /// <summary>
    /// Ogni quanto controllare se eseguire il job; di default l'intervallo del job.
    /// </summary>
    protected virtual TimeSpan IntervalloControllo(BackgroundJobState job) => job.Interval;

    /// <summary>
    /// Se il job va eseguito a questo controllo; di default sempre.
    /// </summary>
    protected virtual Task<bool> DeveEseguireAsync(IServiceProvider services, BackgroundJobState job, CancellationToken ct) =>
        Task.FromResult(true);

    /// <summary>
    /// Il lavoro del job.
    /// </summary>
    protected abstract Task EseguiLavoroAsync(IServiceProvider services, CancellationToken ct);

    protected TimeProvider TimeProvider => timeProvider;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var job = jobRegistry.GetAll().Single(j => j.Id == jobId);
        var intervallo = IntervalloControllo(job);

        using var timer = new PeriodicTimer(intervallo, timeProvider);

        do
        {
            if (!job.IsEnabled || !await DeveEseguireOraAsync(job, stoppingToken) || !jobRegistry.TryStart(jobId))
                continue;

            await EseguiAsync(intervallo, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<bool> DeveEseguireOraAsync(BackgroundJobState job, CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            return await DeveEseguireAsync(scope.ServiceProvider, job, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Errore nel controllo del background job {JobId}.", jobId);
            return false;
        }
    }

    private async Task EseguiAsync(TimeSpan intervallo, CancellationToken stoppingToken)
    {
        var startedAt = timeProvider.GetUtcNow();
        var stopwatch = Stopwatch.StartNew();
        var executionId = 0;

        jobRegistry.MarkStarted(jobId, startedAt);

        try
        {
            using var scope = scopeFactory.CreateScope();

            var executionService = scope.ServiceProvider
                .GetRequiredService<IBackgroundJobExecutionService>();

            executionId = await executionService.StartAsync(jobId, startedAt, false, stoppingToken);

            await EseguiLavoroAsync(scope.ServiceProvider, stoppingToken);

            stopwatch.Stop();

            var completedAt = timeProvider.GetUtcNow();

            await executionService.CompleteAsync(
                executionId,
                completedAt,
                stopwatch.ElapsedMilliseconds,
                stoppingToken);

            jobRegistry.MarkCompleted(
                jobId,
                completedAt,
                stopwatch.ElapsedMilliseconds,
                completedAt.Add(intervallo));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            var completedAt = timeProvider.GetUtcNow();

            if (executionId != 0)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();

                    await scope.ServiceProvider
                        .GetRequiredService<IBackgroundJobExecutionService>()
                        .FailAsync(executionId, completedAt, stopwatch.ElapsedMilliseconds, ex.Message, stoppingToken);
                }
                catch (Exception persistenceException)
                {
                    logger.LogError(
                        persistenceException,
                        "Errore durante la registrazione del fallimento del background job {JobId}.",
                        jobId);
                }
            }

            jobRegistry.MarkFailed(
                jobId,
                completedAt,
                stopwatch.ElapsedMilliseconds,
                completedAt.Add(intervallo),
                ex.Message);

            logger.LogError(ex, "Errore durante l'esecuzione del background job {JobId}.", jobId);
        }
        finally
        {
            jobRegistry.Release(jobId);
        }
    }
}
