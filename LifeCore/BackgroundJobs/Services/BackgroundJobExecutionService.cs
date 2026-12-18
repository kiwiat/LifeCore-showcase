using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.Services;

/// <summary>
/// Gestisce la persistenza dello storico delle esecuzioni dei background job.
/// </summary>
public class BackgroundJobExecutionService(AppDbContext db)
    : IBackgroundJobExecutionService
{
    /// <inheritdoc />
    public async Task<int> StartAsync(
        string jobId,
        DateTimeOffset startedAt,
        bool manual,
        CancellationToken ct)
    {
        var execution = new BackgroundJobExecution
        {
            JobId = jobId,
            StartedAt = startedAt,
            Manual = manual
        };

        db.BackgroundJobExecutions.Add(execution);

        await db.SaveChangesAsync(ct);

        return execution.Id;
    }

    /// <inheritdoc />
    public async Task CompleteAsync(
        int executionId,
        DateTimeOffset completedAt,
        long durationMs,
        CancellationToken ct)
    {
        var execution = await GetExecutionAsync(executionId, ct);

        execution.CompletedAt = completedAt;
        execution.DurationMs = durationMs;
        execution.Success = true;
        execution.Error = null;

        await db.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task FailAsync(
        int executionId,
        DateTimeOffset completedAt,
        long durationMs,
        string error,
        CancellationToken ct)
    {
        var execution = await GetExecutionAsync(executionId, ct);

        execution.CompletedAt = completedAt;
        execution.DurationMs = durationMs;
        execution.Success = false;
        execution.Error = error;

        await db.SaveChangesAsync(ct);
    }

    private async Task<BackgroundJobExecution> GetExecutionAsync(
        int executionId,
        CancellationToken ct)
    {
        var execution = await db.BackgroundJobExecutions
            .SingleOrDefaultAsync(
                e => e.Id == executionId,
                ct);

        return execution
               ?? throw new InvalidOperationException(
                   $"L'esecuzione del background job '{executionId}' non è stata trovata.");
    }
}