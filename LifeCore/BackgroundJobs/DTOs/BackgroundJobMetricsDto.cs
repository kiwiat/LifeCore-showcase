namespace LifeCore.BackgroundJobs.DTOs;

/// <summary>
/// Rappresenta le metriche aggregate di un background job.
/// </summary>
/// <param name="JobId">Identificativo del background job.</param>
/// <param name="TotalExecutions">Numero totale di esecuzioni.</param>
/// <param name="SuccessfulExecutions">Numero di esecuzioni completate con successo.</param>
/// <param name="FailedExecutions">Numero di esecuzioni fallite.</param>
/// <param name="SuccessRate">Percentuale di esecuzioni completate con successo.</param>
/// <param name="AverageDurationMs">Durata media delle esecuzioni in millisecondi.</param>
/// <param name="MinDurationMs">Durata minima delle esecuzioni in millisecondi.</param>
/// <param name="MaxDurationMs">Durata massima delle esecuzioni in millisecondi.</param>
/// <param name="LastExecutionAt">Data e ora dell'ultima esecuzione.</param>
public record BackgroundJobMetricsDto(
    string JobId,
    int TotalExecutions,
    int SuccessfulExecutions,
    int FailedExecutions,
    double SuccessRate,
    double? AverageDurationMs,
    long? MinDurationMs,
    long? MaxDurationMs,
    DateTimeOffset? LastExecutionAt);