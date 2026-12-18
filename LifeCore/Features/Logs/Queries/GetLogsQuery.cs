using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Logs.Queries;

/// <summary>
/// Richiede il recupero dei log applicativi.
/// </summary>
/// <param name="Message">Testo da cercare nel messaggio del log.</param>
/// <param name="Level">Livello del log da filtrare.</param>
/// <param name="OrderByDurataMs">Indica se ordinare per durata in millisecondi.</param>
/// <param name="OrderByTimestamp">Indica se ordinare per timestamp.</param>
public record GetLogsQuery(
    string? Message = null,
    string? Level = null,
    string? TimestampOrder = null,
    string? DurataMsOrder = null) : IRequest<List<LogDto>>;

/// <summary>
/// Rappresenta i dati di un log restituiti dall'API.
/// </summary>
/// <param name="Id">Identificativo del log.</param>
/// <param name="Message">Messaggio del log.</param>
/// <param name="MessageTemplate">Template utilizzato per generare il messaggio.</param>
/// <param name="Level">Livello del log.</param>
/// <param name="TimeStamp">Data e ora del log.</param>
/// <param name="Exception">Eventuale eccezione associata al log.</param>
/// <param name="LogEvent">Evento Serilog completo serializzato in JSON.</param>
/// <param name="Richiesta">Nome della richiesta associata al log.</param>
/// <param name="DurataMs">Durata dell'operazione in millisecondi.</param>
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

/// <summary>
/// Gestisce il recupero dei log applicativi.
/// </summary>
public class GetLogsHandler(AppDbContext db)
    : IRequestHandler<GetLogsQuery, List<LogDto>>
{
    /// <summary>
    /// Recupera i log applicativi applicando i filtri e gli ordinamenti richiesti.
    /// </summary>
    /// <param name="query">Parametri di ricerca e ordinamento.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Elenco dei log applicativi.</returns>
    public async Task<List<LogDto>> Handle(
        GetLogsQuery query,
        CancellationToken ct)
    {
        IQueryable<Log> logs = db.Logs
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Message))
        {
            logs = logs.Where(l =>
                l.Message != null &&
                l.Message.Contains(query.Message));
        }

        if (!string.IsNullOrWhiteSpace(query.Level))
        {
            logs = logs.Where(l => l.Level == query.Level);
        }

        IOrderedQueryable<Log> orderedLogs;

        if (query.DurataMsOrder == "asc")
        {
            orderedLogs = logs
                .OrderBy(l => l.DurataMs)
                .ThenByDescending(l => l.TimeStamp);
        }
        else if (query.DurataMsOrder == "desc")
        {
            orderedLogs = logs
                .OrderByDescending(l => l.DurataMs)
                .ThenByDescending(l => l.TimeStamp);
        }
        else if (query.TimestampOrder == "asc")
        {
            orderedLogs = logs.OrderBy(l => l.TimeStamp);
        }
        else
        {
            orderedLogs = logs.OrderByDescending(l => l.TimeStamp);
        }

        return await orderedLogs
            .Select(l => new LogDto(
                l.Id,
                l.Message,
                l.MessageTemplate,
                l.Level,
                l.TimeStamp,
                l.Exception,
                l.LogEvent,
                l.Richiesta,
                l.DurataMs))
            .ToListAsync(ct);
    }
}