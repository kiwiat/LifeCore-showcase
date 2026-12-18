namespace LifeCoreUI.Models.Logs;

/// <summary>
/// Rappresenta un log applicativo restituito dall'API.
/// </summary>
public record LogDto(
    int Id,
    string? Message,
    string? MessageTemplate,
    string? Level,
    DateTime TimeStamp,
    string? Exception,
    string? LogEvent,
    string? Richiesta,
    long? DurataMs);