namespace LifeCoreUI.Models.Activity;

/// <summary>
/// Rappresenta un'attività recente visualizzata nella dashboard.
/// </summary>
public record RecentActivityDto(
    string Tipo,
    string Titolo,
    DateTimeOffset Timestamp);