namespace LifeCore.BackgroundJobs.Interfaces;

/// <summary>
/// Gestisce la persistenza dello storico delle esecuzioni dei background job.
/// </summary>
public interface IBackgroundJobExecutionService
{
    /// <summary>
    /// Registra l'avvio di un'esecuzione.
    /// </summary>
    /// <param name="jobId">Identificativo del background job.</param>
    /// <param name="startedAt">Data e ora di avvio.</param>
    /// <param name="ct">Token di cancellazione.</param>
    /// <returns>Identificativo dell'esecuzione creata.</returns>
    Task<int> StartAsync(
        string jobId,
        DateTimeOffset startedAt,
        bool manual,
        CancellationToken ct);

    /// <summary>
    /// Registra il completamento con successo di un'esecuzione.
    /// </summary>
    /// <param name="executionId">Identificativo dell'esecuzione.</param>
    /// <param name="completedAt">Data e ora di completamento.</param>
    /// <param name="durationMs">Durata in millisecondi.</param>
    /// <param name="ct">Token di cancellazione.</param>
    Task CompleteAsync(
        int executionId,
        DateTimeOffset completedAt,
        long durationMs,
        CancellationToken ct);

    /// <summary>
    /// Registra il fallimento di un'esecuzione.
    /// </summary>
    /// <param name="executionId">Identificativo dell'esecuzione.</param>
    /// <param name="completedAt">Data e ora di completamento.</param>
    /// <param name="durationMs">Durata in millisecondi.</param>
    /// <param name="error">Messaggio dell'errore.</param>
    /// <param name="ct">Token di cancellazione.</param>
    Task FailAsync(
        int executionId,
        DateTimeOffset completedAt,
        long durationMs,
        string error,
        CancellationToken ct);
}