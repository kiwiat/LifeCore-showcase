namespace LifeCore.BackgroundJobs.Interfaces;

/// <summary>
/// Esegue manualmente un background job.
/// </summary>
public interface IBackgroundJobRunner
{
    /// <summary>
    /// Esegue il background job specificato.
    /// </summary>
    /// <param name="jobId">Identificativo del background job.</param>
    /// <param name="ct">Token di cancellazione.</param>
    Task RunAsync(string jobId, CancellationToken ct);
}