namespace LifeCore.BackgroundJobs.Interfaces;

/// <summary>
/// Gestisce lo stato runtime dei background job applicativi.
/// </summary>
public interface IBackgroundJobRegistry
{
    /// <summary>
    /// Inizializza lo stato runtime di un background job
    /// utilizzando la configurazione e lo storico persistiti.
    /// </summary>
    /// <param name="id">Identificativo del job.</param>
    /// <param name="isEnabled">
    /// Indica se l'esecuzione automatica del job è abilitata.
    /// </param>
    /// <param name="lastSuccess">
    /// Esito dell'ultima esecuzione, se presente.
    /// </param>
    /// <param name="lastStartedAt">
    /// Data e ora di avvio dell'ultima esecuzione.
    /// </param>
    /// <param name="lastCompletedAt">
    /// Data e ora di completamento dell'ultima esecuzione.
    /// </param>
    /// <param name="lastDurationMs">
    /// Durata dell'ultima esecuzione in millisecondi.
    /// </param>
    /// <param name="lastError">
    /// Errore dell'ultima esecuzione, se presente.
    /// </param>
    void InitializeState(
        string id,
        bool isEnabled,
        bool? lastSuccess,
        DateTimeOffset? lastStartedAt,
        DateTimeOffset? lastCompletedAt,
        long? lastDurationMs,
        string? lastError);
    /// <summary>
    /// Rilascia lo stato di esecuzione del background job.
    /// </summary>
    /// <param name="id">Identificativo del background job.</param>
    void Release(string id);
    /// <summary>
    /// Tenta di avviare un background job.
    /// </summary>
    /// <param name="id">Identificativo del background job.</param>
    /// <returns>
    /// <c>true</c> se il job è stato avviato;
    /// <c>false</c> se era già in esecuzione.
    /// </returns>
    bool TryStart(string id);
    /// <summary>
    /// Registra un nuovo background job.
    /// </summary>
    void Register(
        string id,
        string name,
        string description,
        TimeSpan interval);

    /// <summary>
    /// Restituisce lo stato di tutti i background job registrati.
    /// </summary>
    IReadOnlyCollection<BackgroundJobState> GetAll();

    /// <summary>
    /// Imposta la data e ora della prossima esecuzione.
    /// </summary>
    void SetNextRun(
        string id,
        DateTimeOffset nextRunAt);

    /// <summary>
    /// Segnala l'inizio dell'esecuzione di un job.
    /// </summary>
    void MarkStarted(
        string id,
        DateTimeOffset startedAt);

    /// <summary>
    /// Segnala il completamento corretto di un job.
    /// </summary>
    void MarkCompleted(
        string id,
        DateTimeOffset completedAt,
        long durationMs,
        DateTimeOffset nextRunAt);

    /// <summary>
    /// Segnala il fallimento di un job.
    /// </summary>
    void MarkFailed(
        string id,
        DateTimeOffset completedAt,
        long durationMs,
        DateTimeOffset nextRunAt,
        string error);

    /// <summary>
    /// Abilita un background job.
    /// </summary>
    /// <param name="id"></param>
    void Enable(string id);
    
    /// <summary>
    /// Disabilita un background job.
    /// </summary>
    /// <param name="id"></param>
    void Disable(string id);
}