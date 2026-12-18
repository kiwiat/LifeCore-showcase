using LifeCore.Features.Logs.DTOs;
using LifeCore.Features.Logs.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Gestisce le operazioni sui log applicativi.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/logs")]
public class LogsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce i log applicativi applicando gli eventuali filtri richiesti.
    /// </summary>
    /// <param name="message">Testo da cercare nel messaggio del log.</param>
    /// <param name="level">Livello del log da filtrare.</param>
    /// <param name="orderByDurataMs">
    /// Se valorizzato, ordina per durata in millisecondi.
    /// True per ordine decrescente, false per crescente.
    /// </param>
    /// <param name="orderByTimestamp">
    /// Se valorizzato, ordina per timestamp.
    /// True per ordine decrescente, false per crescente.
    /// </param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <returns>Elenco dei log applicativi.</returns>
    /// <response code="200">Elenco dei log restituito correttamente.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<LogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<LogDto>>> GetAll(
        [FromQuery] string? message,
        [FromQuery] string? level,
        [FromQuery] string? timestampOrder,
        [FromQuery] string? durataMsOrder,
        CancellationToken ct)
    {
        return Ok(await sender.Send(
            new GetLogsQuery(
                message,
                level,
                timestampOrder,
                durataMsOrder),
            ct));
    }
}