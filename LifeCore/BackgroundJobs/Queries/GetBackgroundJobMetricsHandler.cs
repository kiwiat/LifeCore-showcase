using LifeCore.BackgroundJobs.DTOs;
using LifeCore.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.Queries;


/// <summary>
/// Richiede le metriche aggregate di un background job.
/// </summary>
/// <param name="JobId">Identificativo del background job.</param>
public record GetBackgroundJobMetricsQuery(
    string JobId) : IRequest<BackgroundJobMetricsDto?>;

/// <summary>
/// Gestisce il recupero delle metriche di un background job.
/// </summary>
public class GetBackgroundJobMetricsHandler(
    AppDbContext db)
    : IRequestHandler<
        GetBackgroundJobMetricsQuery,
        BackgroundJobMetricsDto?>
{
    /// <summary>
    /// Calcola le metriche aggregate del background job richiesto.
    /// </summary>
    /// <param name="query">Query contenente l'identificativo del job.</param>
    /// <param name="ct">Token di cancellazione.</param>
    /// <returns>
    /// Metriche aggregate del job oppure <see langword="null"/>
    /// se non esistono esecuzioni.
    /// </returns>
    public async Task<BackgroundJobMetricsDto?> Handle(
    GetBackgroundJobMetricsQuery query,
        CancellationToken ct)
    {
        var executions = db.BackgroundJobExecutions
            .AsNoTracking()
            .Where(e => e.JobId == query.JobId);

        var totalExecutions = await executions.CountAsync(ct);

        if (totalExecutions == 0)
        {
            return null;
        }

        var successfulExecutions = await executions
            .CountAsync(e => e.Success == true, ct);

        var failedExecutions = await executions
            .CountAsync(e => e.Success == false, ct);

        var averageDurationMs = await executions
            .Where(e => e.DurationMs.HasValue)
            .AverageAsync(
                e => (double?)e.DurationMs,
                ct);

        var minDurationMs = await executions
            .Where(e => e.DurationMs.HasValue)
            .MinAsync(
                e => e.DurationMs,
                ct);

        var maxDurationMs = await executions
            .Where(e => e.DurationMs.HasValue)
            .MaxAsync(
                e => e.DurationMs,
                ct);

        var lastExecutionAt = await executions
            .MaxAsync(
                e => (DateTimeOffset?)e.StartedAt,
                ct);

        var successRate =
            (double)successfulExecutions / totalExecutions * 100;

        return new BackgroundJobMetricsDto(
            query.JobId,
            totalExecutions,
            successfulExecutions,
            failedExecutions,
            successRate,
            averageDurationMs,
            minDurationMs,
            maxDurationMs,
            lastExecutionAt);
    }
}