using System.Collections.Concurrent;
using LifeCore.BackgroundJobs.Interfaces;

namespace LifeCore.BackgroundJobs.Services;

/// <summary>
/// Mantiene in memoria lo stato dei background job applicativi.
/// </summary>
public class BackgroundJobRegistry : IBackgroundJobRegistry
{
    private readonly ConcurrentDictionary<string, BackgroundJobState> jobs = new();
    private readonly ConcurrentDictionary<string, object> locks = new();
    
    
    private object GetLock(string id)
    {
        return locks.GetOrAdd(id, _ => new object());
    }
    
    /// <inheritdoc />
    public void InitializeState(
        string id,
        bool isEnabled,
        bool? lastSuccess,
        DateTimeOffset? lastStartedAt,
        DateTimeOffset? lastCompletedAt,
        long? lastDurationMs,
        string? lastError)
    {
        var job = GetJob(id);

        job.IsEnabled = isEnabled;
        job.IsRunning = false;
        job.LastSuccess = lastSuccess;
        job.LastStartedAt = lastStartedAt;
        job.LastCompletedAt = lastCompletedAt;
        job.LastDurationMs = lastDurationMs;
        job.LastError = lastError;
    }
    
    /// <inheritdoc />
    public bool TryStart(string id)
    {
        var job = GetJob(id);
        var jobLock = GetLock(id);

        lock (jobLock)
        {
            if (job.IsRunning)
            {
                return false;
            }

            job.IsRunning = true;

            return true;
        }
    }
    /// <inheritdoc />
    public void Register(
        string id,
        string name,
        string description,
        TimeSpan interval)
    {
        var state = new BackgroundJobState
        {
            Id = id,
            Name = name,
            Description = description,
            Interval = interval,
            IsEnabled = false
        };

        if (!jobs.TryAdd(id, state))
        {
            throw new InvalidOperationException(
                $"Il background job '{id}' è già stato registrato.");
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<BackgroundJobState> GetAll()
    {
        return jobs.Values.ToList();
    }

    /// <inheritdoc />
    public void SetNextRun(
        string id,
        DateTimeOffset nextRunAt)
    {
        var job = GetJob(id);

        job.NextRunAt = nextRunAt;
    }

    /// <inheritdoc />
    public void MarkStarted(
        string id,
        DateTimeOffset startedAt)
    {
        var job = GetJob(id);

        job.IsRunning = true;
        job.LastStartedAt = startedAt;
        job.LastSuccess = null;
        job.LastError = null;
    }

    /// <inheritdoc />
    public void MarkCompleted(
        string id,
        DateTimeOffset completedAt,
        long durationMs,
        DateTimeOffset nextRunAt)
    {
        var job = GetJob(id);
        var jobLock = GetLock(id);

        lock (jobLock)
        {
            job.IsRunning = false;
            job.LastSuccess = true;
            job.LastCompletedAt = completedAt;
            job.LastDurationMs = durationMs;
            job.NextRunAt = nextRunAt;
            job.LastError = null;
        }
    }
    /// <summary>
    /// Questo metodo non modifica storico, LastSuccess, NextRunAt ecc. Fa solo una cosa: libera il job.
    /// </summary>
    /// <param name="id"></param>
    public void Release(string id)
    {
        var job = GetJob(id);
        var jobLock = GetLock(id);

        lock (jobLock)
        {
            job.IsRunning = false;
        }
    }
    /// <inheritdoc />
    public void MarkFailed(
        string id,
        DateTimeOffset completedAt,
        long durationMs,
        DateTimeOffset nextRunAt,
        string error)
    {
        var job = GetJob(id);
        var jobLock = GetLock(id);

        lock (jobLock)
        {
            job.IsRunning = false;
            job.LastSuccess = false;
            job.LastCompletedAt = completedAt;
            job.LastDurationMs = durationMs;
            job.NextRunAt = nextRunAt;
            job.LastError = error;
        }
    }

    private BackgroundJobState GetJob(string id)
    {
        if (!jobs.TryGetValue(id, out var job))
        {
            throw new InvalidOperationException(
                $"Il background job '{id}' non è registrato.");
        }

        return job;
    }

    /// <inheritdoc />
    public void Enable(string id)
    {
        var job = GetJob(id);
        job.IsEnabled = true;
    }

    /// <inheritdoc />
    public void Disable(string id)
    {
        var job = GetJob(id);
        job.IsEnabled = false;
    }
}