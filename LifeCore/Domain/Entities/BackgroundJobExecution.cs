namespace LifeCore.Domain.Entities;

/// <summary>
/// Rappresenta l'esecuzione di un background job.
/// </summary>
public class BackgroundJobExecution
{
    /// <summary>
    /// Identificativo univoco dell'esecuzione.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Identificativo del background job.
    /// </summary>
    public required string JobId { get; set; }

    /// <summary>
    /// Data e ora di avvio dell'esecuzione.
    /// </summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>
    /// Data e ora di completamento dell'esecuzione.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// Durata dell'esecuzione in millisecondi.
    /// </summary>
    public long? DurationMs { get; set; }

    /// <summary>
    /// Indica se l'esecuzione è terminata con successo.
    /// </summary>
    public bool? Success { get; set; }

    /// <summary>
    /// Errore verificatosi durante l'esecuzione.
    /// </summary>
    public string? Error { get; set; }
    /// <summary>
    /// Indica se l'esecuzione e stata avviata manualmente.
    /// </summary>
    public bool Manual  { get; set; }
}