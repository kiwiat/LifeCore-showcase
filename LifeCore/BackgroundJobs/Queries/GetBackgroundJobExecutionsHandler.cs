using LifeCore.BackgroundJobs.DTOs;
using LifeCore.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.Queries;


/// <summary>
/// Recupera lo storico delle esecuzioni di un background job.
/// </summary>
/// <param name="JobId">Identificativo del background job.</param>
/// <param name="Limit">Numero massimo di esecuzioni da restituire.</param>
public record GetBackgroundJobExecutionsQuery(
    string JobId,
    int Limit = 50) : IRequest<List<BackgroundJobExecutionDto>>;

/// <summary>
/// Gestisce il recupero dello storico delle esecuzioni di un background job.
/// </summary>
public class GetBackgroundJobExecutionsHandler(
    AppDbContext db)
    : IRequestHandler<
        GetBackgroundJobExecutionsQuery,
        List<BackgroundJobExecutionDto>>
{
    /// <inheritdoc />
    public async Task<List<BackgroundJobExecutionDto>> Handle(
        GetBackgroundJobExecutionsQuery query,
        CancellationToken ct)
    {
        var limit = Math.Clamp(
            query.Limit,
            1,
            100);

        return await db.BackgroundJobExecutions
            .AsNoTracking()
            .Where(e => e.JobId == query.JobId)
            .OrderByDescending(e => e.StartedAt)
            .Take(limit)
            .Select(e => new BackgroundJobExecutionDto(
                e.Id,
                e.JobId,
                e.StartedAt,
                e.CompletedAt,
                e.DurationMs,
                e.Success,
                e.Error,
                e.Manual))
            .ToListAsync(ct);
    }
}