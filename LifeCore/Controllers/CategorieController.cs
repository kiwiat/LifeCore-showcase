using LifeCore.Features.Categorie.Commands;
using LifeCore.Features.Categorie.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Gestisce le categorie dei movimenti. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/categorie")]
public class CategorieController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce le categorie, eventualmente solo di un tipo.
    /// </summary>
    /// <response code="200">Elenco restituito correttamente.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<CategoriaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoriaDto>>> GetAll(
        [FromQuery] GetCategorieQuery query,
        CancellationToken ct)
    {
        return Ok(await sender.Send(query, ct));
    }

    /// <summary>
    /// Crea una nuova categoria.
    /// </summary>
    /// <response code="201">Categoria creata correttamente.</response>
    /// <response code="400">I dati della categoria non sono validi.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crea(
        CreaCategoriaCommand command,
        CancellationToken ct)
    {
        var id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetAll), new { id }, new { id });
    }
}
