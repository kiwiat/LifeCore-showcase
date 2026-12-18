using LifeCore.Features.Ricorrenze.Commands;
using LifeCore.Features.Ricorrenze.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Gestisce le ricorrenze e le proposte da confermare. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/ricorrenze")]
public class RicorrenzeController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce tutte le ricorrenze con la prossima scadenza.
    /// </summary>
    /// <response code="200">Elenco restituito correttamente.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<RicorrenzaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RicorrenzaDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await sender.Send(new GetRicorrenzeQuery(), ct));
    }

    /// <summary>
    /// Crea una ricorrenza ed elabora subito le scadenze già arrivate.
    /// </summary>
    /// <response code="201">Ricorrenza creata correttamente.</response>
    /// <response code="400">I dati della ricorrenza non sono validi.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crea(CreaRicorrenzaCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetAll), new { id }, new { id });
    }

    /// <summary>
    /// Modifica una ricorrenza; vale solo per le scadenze future.
    /// </summary>
    /// <response code="204">Ricorrenza modificata correttamente.</response>
    /// <response code="400">I dati della ricorrenza non sono validi.</response>
    /// <response code="404">Ricorrenza non trovata.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modifica(int id, ModificaRicorrenzaCommand command, CancellationToken ct)
    {
        var trovata = await sender.Send(command with { Id = id }, ct);

        return trovata ? NoContent() : NotFound();
    }

    /// <summary>
    /// Elimina una ricorrenza e le sue proposte; i movimenti registrati restano.
    /// </summary>
    /// <response code="204">Ricorrenza eliminata correttamente.</response>
    /// <response code="404">Ricorrenza non trovata.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Elimina(int id, CancellationToken ct)
    {
        var eliminata = await sender.Send(new EliminaRicorrenzaCommand(id), ct);

        return eliminata ? NoContent() : NotFound();
    }

    /// <summary>
    /// Restituisce le proposte in attesa di conferma.
    /// </summary>
    /// <response code="200">Elenco restituito correttamente.</response>
    [HttpGet("da-confermare")]
    [ProducesResponseType(typeof(List<MovimentoDaConfermareDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MovimentoDaConfermareDto>>> GetDaConfermare(CancellationToken ct)
    {
        return Ok(await sender.Send(new GetMovimentiDaConfermareQuery(), ct));
    }

    /// <summary>
    /// Conferma una proposta, eventualmente con importo e data corretti.
    /// </summary>
    /// <response code="204">Movimento registrato.</response>
    /// <response code="400">Importo o data non validi.</response>
    /// <response code="404">Proposta non trovata.</response>
    [HttpPost("da-confermare/{id:int}/conferma")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Conferma(int id, ConfermaMovimentoCommand command, CancellationToken ct)
    {
        var trovata = await sender.Send(command with { Id = id }, ct);

        return trovata ? NoContent() : NotFound();
    }

    /// <summary>
    /// Salta una proposta: quella scadenza non verrà registrata.
    /// </summary>
    /// <response code="204">Proposta saltata.</response>
    /// <response code="404">Proposta non trovata.</response>
    [HttpPost("da-confermare/{id:int}/salta")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Salta(int id, CancellationToken ct)
    {
        var trovata = await sender.Send(new SaltaMovimentoCommand(id), ct);

        return trovata ? NoContent() : NotFound();
    }
}
