namespace LifeCore.BackgroundJobs;

/// <summary>
/// Rappresenta lo stato runtime di un background job.
/// </summary>
public class BackgroundJobState
{
    /// <summary>
    /// Identificativo univoco del job.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Nome descrittivo del job.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Descrizione del job.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Intervallo previsto tra un'esecuzione e la successiva.
    /// </summary>
    public TimeSpan Interval { get; internal set; }

    /// <summary>
    /// Indica se il job è attualmente in esecuzione.
    /// </summary>
    public bool IsRunning { get; internal set; }

    /// <summary>
    /// Indica se l'ultima esecuzione è terminata correttamente.
    /// </summary>
    public bool? LastSuccess { get; internal set; }

    /// <summary>
    /// Data e ora di inizio dell'ultima esecuzione.
    /// </summary>
    public DateTimeOffset? LastStartedAt { get; internal set; }

    /// <summary>
    /// Data e ora di completamento dell'ultima esecuzione.
    /// </summary>
    public DateTimeOffset? LastCompletedAt { get; internal set; }

    /// <summary>
    /// Durata dell'ultima esecuzione in millisecondi.
    /// </summary>
    public long? LastDurationMs { get; internal set; }

    /// <summary>
    /// Data e ora prevista per la prossima esecuzione.
    /// </summary>
    public DateTimeOffset? NextRunAt { get; internal set; }

    /// <summary>
    /// Messaggio dell'ultimo errore verificatosi durante l'esecuzione.
    /// </summary>
    public string? LastError { get; internal set; }
    /// <summary>
    /// Indica se il background job e abilitato all'esecuzione.
    /// </summary>
    public bool IsEnabled  { get; internal set; }
}