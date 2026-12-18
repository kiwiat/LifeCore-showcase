namespace LifeCoreUI.Models.BackgroundJobs;

/// <summary>
/// Rappresenta lo stato di un background job restituito dalle API.
/// </summary>
/// <param name="Id">
/// Identificativo del background job.
/// </param>
/// <param name="Name">
/// Nome visualizzato del background job.
/// </param>
/// <param name="Description">
/// Descrizione del background job.
/// </param>
/// <param name="Interval">
/// Intervallo previsto tra le esecuzioni automatiche.
/// </param>
/// <param name="IsRunning">
/// Indica se il background job è attualmente in esecuzione.
/// </param>
/// <param name="LastSuccess">
/// Indica se l'ultima esecuzione è terminata con successo.
/// </param>
/// <param name="LastStartedAt">
/// Data e ora di avvio dell'ultima esecuzione.
/// </param>
/// <param name="LastCompletedAt">
/// Data e ora di completamento dell'ultima esecuzione.
/// </param>
/// <param name="LastDurationMs">
/// Durata dell'ultima esecuzione in millisecondi.
/// </param>
/// <param name="NextRunAt">
/// Data e ora prevista per la prossima esecuzione automatica.
/// </param>
/// <param name="LastError">
/// Errore dell'ultima esecuzione, se presente.
/// </param>
/// <param name="IsEnabled">
/// Indica se il background job è abilitato all'esecuzione automatica.
/// </param>
public record BackgroundJobStateDto(
    string Id,
    string Name,
    string Description,
    TimeSpan Interval,
    bool IsRunning,
    bool? LastSuccess,
    DateTimeOffset? LastStartedAt,
    DateTimeOffset? LastCompletedAt,
    long? LastDurationMs,
    DateTimeOffset? NextRunAt,
    string? LastError,
    bool IsEnabled);