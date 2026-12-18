namespace LifeCore.BackgroundJobs.DTOs;

/// <summary>
/// Rappresenta i dati di un'esecuzione di un background job.
/// </summary>
public record BackgroundJobExecutionDto(
    int Id,
    string JobId,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    long? DurationMs,
    bool? Success,
    string? Error,
    bool Manual);