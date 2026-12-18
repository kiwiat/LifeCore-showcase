namespace LifeCore.Domain.Entities;

/// <summary>
/// Rappresenta un record di log persistito nella tabella Logs.
/// </summary>
public class Log
{
    /// <summary>
    /// Identificativo univoco del log.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Messaggio del log renderizzato da Serilog.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Template utilizzato per generare il messaggio del log.
    /// </summary>
    public string? MessageTemplate { get; set; }

    /// <summary>
    /// Livello del log, ad esempio Information, Warning o Error.
    /// </summary>
    public string? Level { get; set; }

    /// <summary>
    /// Data e ora in cui è stato generato il log.
    /// </summary>
    public DateTime TimeStamp { get; set; }

    /// <summary>
    /// Dettagli dell'eventuale eccezione associata al log.
    /// </summary>
    public string? Exception { get; set; }

    /// <summary>
    /// Evento Serilog completo serializzato in formato JSON.
    /// </summary>
    public string? LogEvent { get; set; }

    /// <summary>
    /// Nome della richiesta MediatR associata al log, se presente.
    /// </summary>
    public string? Richiesta { get; set; }

    /// <summary>
    /// Durata dell'operazione in millisecondi, se disponibile.
    /// </summary>
    public long? DurataMs { get; set; }
}