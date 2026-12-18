namespace LifeCore.Domain.Entities;

/// <summary>
/// Rappresenta la configurazione persistente di un background job.
/// </summary>
public class BackgroundJob
{
    /// <summary>
    /// Identificativo univoco del background job.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Nome descrittivo del background job.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Descrizione del background job.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Intervallo di esecuzione automatica del job.
    /// </summary>
    public TimeSpan Interval { get; set; }

    /// <summary>
    /// Indica se l'esecuzione automatica del job è abilitata.
    /// </summary>
    public bool IsEnabled { get; set; }
}