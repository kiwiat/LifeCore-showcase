using LifeCore.Features.Statistiche.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Statistiche su entrate, uscite e risparmio. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/statistiche")]
public class StatisticheController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce le statistiche di un mese (di default quello in corso).
    /// </summary>
    /// <response code="200">Statistiche calcolate correttamente.</response>
    /// <response code="400">Periodo non valido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(StatisticheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StatisticheDto>> Get(
        [FromQuery] GetStatisticheQuery query,
        CancellationToken ct)
    {
        return Ok(await sender.Send(query, ct));
    }

    /// <summary>
    /// Restituisce tutte le uscite registrate fino a oggi, per categoria e per mese.
    /// </summary>
    /// <response code="200">Quadro calcolato correttamente.</response>
    [HttpGet("quadro-spese")]
    [ProducesResponseType(typeof(QuadroSpeseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuadroSpeseDto>> GetQuadroSpese(CancellationToken ct)
    {
        return Ok(await sender.Send(new GetQuadroSpeseQuery(), ct));
    }
}
