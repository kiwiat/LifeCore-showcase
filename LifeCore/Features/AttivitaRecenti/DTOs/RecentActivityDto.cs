namespace LifeCore.Features.AttivitaRecenti.DTOs;

/// <summary>
/// Rappresenta un'attività recente visualizzata nella dashboard.
/// </summary>
/// <param name="Tipo">Tipologia dell'attività.</param>
/// <param name="Titolo">Descrizione sintetica dell'attività.</param>
/// <param name="Timestamp">Data e ora in cui si è verificata l'attività.</param>
public record RecentActivityDto(
    string Tipo,
    string Titolo,
    DateTimeOffset Timestamp);