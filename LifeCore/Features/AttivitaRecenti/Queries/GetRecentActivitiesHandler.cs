using LifeCore.Data;
using LifeCore.Features.AttivitaRecenti.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.AttivitaRecenti.Queries;

/// <summary>
/// Recupera le attività più recenti e significative della piattaforma.
/// </summary>
/// <param name="Limit">Numero massimo di attività da restituire.</param>
public record GetRecentActivitiesQuery(
    int Limit = 10) : IRequest<List<RecentActivityDto>>;

/// <summary>
/// Gestisce il recupero delle attività recenti della piattaforma.
/// </summary>
public class GetRecentActivitiesHandler(
    AppDbContext db)
    : IRequestHandler<
        GetRecentActivitiesQuery,
        List<RecentActivityDto>>
{
    /// <inheritdoc />
    public async Task<List<RecentActivityDto>> Handle(
        GetRecentActivitiesQuery query,
        CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit, 1, 50);

        var logActivities = await db.Logs
                .AsNoTracking()
                .Where(log =>
                    (
                        log.Richiesta == "CreaFatturaCommand" ||
                        log.Richiesta == "ModificaFatturaCommand" ||
                        log.Richiesta == "EliminaFatturaCommand" ||
                        log.Richiesta == "PagaFatturaCommand" ||
                        log.Richiesta == "CreateCandidaturaCommand" ||
                        log.Richiesta == "UpdateCandidaturaCommand" ||
                        log.Richiesta == "DeleteCandidaturaCommand"
                    ) &&
                    log.Message != null &&
                    log.Message.StartsWith("Completata elaborazione"))
                .Select(log => new RecentActivityDto(
                    GetTipo(log.Richiesta),
                    GetTitolo(log.Richiesta),
                    log.TimeStamp))
                .ToListAsync(ct);
        
        var jobActivities = await db.BackgroundJobExecutions
            .AsNoTracking()
            .Where(execution =>
                execution.CompletedAt != null &&
                execution.Success != null)
            .Join(
                db.BackgroundJobs.AsNoTracking(),
                execution => execution.JobId,
                job => job.Id,
                (execution, job) => new RecentActivityDto(
                    "BackgroundJob",
                    execution.Success == true
                        ? job.Name + " completato"
                        : job.Name + " fallito",
                    execution.CompletedAt!.Value))
            .ToListAsync(ct);

        return logActivities
            .Concat(jobActivities)
            .OrderByDescending(activity => activity.Timestamp)
            .Take(limit)
            .ToList();
    }

    private static string GetTipo(string? richiesta)
    {
        return richiesta switch
        {
            "CreaFatturaCommand" or
            "ModificaFatturaCommand" or
            "EliminaFatturaCommand" or
            "PagaFatturaCommand"
                => "Fattura",

            "CreateCandidaturaCommand" or
            "UpdateCandidaturaCommand" or
            "DeleteCandidaturaCommand"
                => "Candidatura",

            _ => "Altro"
        };
    }

    private static string GetTitolo(string? richiesta)
    {
        return richiesta switch
        {
            "CreaFatturaCommand"
                => "Fattura creata",

            "ModificaFatturaCommand"
                => "Fattura modificata",

            "EliminaFatturaCommand"
                => "Fattura eliminata",

            "PagaFatturaCommand"
                => "Fattura pagata",

            "CreateCandidaturaCommand"
                => "Candidatura creata",

            "UpdateCandidaturaCommand"
                => "Candidatura modificata",

            "DeleteCandidaturaCommand"
                => "Candidatura eliminata",

            _ => "Attività"
        };
    }
}