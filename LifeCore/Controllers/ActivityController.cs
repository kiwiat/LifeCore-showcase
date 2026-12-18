using LifeCore.Features.AttivitaRecenti.DTOs;
using LifeCore.Features.AttivitaRecenti.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Espone le attività recenti della piattaforma.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/activity")]
public class ActivityController(
    ISender sender) : ControllerBase
{
    /// <summary>
    /// Recupera le attività recenti e significative della piattaforma.
    /// </summary>
    /// <param name="limit">
    /// Numero massimo di attività da restituire.
    /// </param>
    /// <param name="ct">
    /// Token per annullare l'operazione.
    /// </param>
    /// <returns>Elenco delle attività recenti.</returns>
    [HttpGet("recent")]
    [ProducesResponseType(
        typeof(List<RecentActivityDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RecentActivityDto>>> GetRecent(
        [FromQuery] int limit = 10,
        CancellationToken ct = default)
    {
        var activities = await sender.Send(
            new GetRecentActivitiesQuery(limit),
            ct);

        return Ok(activities);
    }
}