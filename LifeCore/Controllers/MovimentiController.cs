using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Gestisce entrate, uscite e saldo del conto. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/movimenti")]
public class MovimentiController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce una pagina di movimenti filtrati, con i totali dei filtrati.
    /// </summary>
    /// <response code="200">Pagina restituita correttamente.</response>
    /// <response code="400">Filtri o paginazione non validi.</response>
    [HttpGet]
    [ProducesResponseType(typeof(MovimentiPaginatiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MovimentiPaginatiDto>> GetAll(
        [FromQuery] GetMovimentiQuery query,
        CancellationToken ct)
    {
        return Ok(await sender.Send(query, ct));
    }

    /// <summary>
    /// Restituisce il saldo attuale del conto.
    /// </summary>
    /// <response code="200">Saldo calcolato correttamente.</response>
    [HttpGet("saldo")]
    [ProducesResponseType(typeof(SaldoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SaldoDto>> GetSaldo(CancellationToken ct)
    {
        return Ok(await sender.Send(new GetSaldoQuery(), ct));
    }

    /// <summary>
    /// Imposta il saldo iniziale del conto.
    /// </summary>
    /// <response code="204">Saldo iniziale aggiornato.</response>
    [HttpPut("saldo-iniziale")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ImpostaSaldoIniziale(
        ImpostaSaldoInizialeCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);

        return NoContent();
    }

    /// <summary>
    /// Registra il profitto attuale del deposito ETF (solo informativo, entra nel patrimonio).
    /// </summary>
    /// <response code="204">Profitto registrato.</response>
    /// <response code="400">Profitto non valido.</response>
    [HttpPut("profitto-deposito")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImpostaProfitto(
        ImpostaProfittoCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);

        return NoContent();
    }

    /// <summary>
    /// Registra una nuova entrata o uscita.
    /// </summary>
    /// <response code="201">Movimento creato correttamente.</response>
    /// <response code="400">I dati del movimento non sono validi.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crea(
        CreaMovimentoCommand command,
        CancellationToken ct)
    {
        var id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetAll), new { id }, new { id });
    }

    /// <summary>
    /// Modifica un movimento esistente.
    /// </summary>
    /// <response code="204">Movimento modificato correttamente.</response>
    /// <response code="400">I dati del movimento non sono validi.</response>
    /// <response code="404">Movimento non trovato.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modifica(
        int id,
        ModificaMovimentoCommand command,
        CancellationToken ct)
    {
        var trovato = await sender.Send(command with { Id = id }, ct);

        return trovato ? NoContent() : NotFound();
    }

    /// <summary>
    /// Elimina un movimento.
    /// </summary>
    /// <response code="204">Movimento eliminato correttamente.</response>
    /// <response code="404">Movimento non trovato.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Elimina(int id, CancellationToken ct)
    {
        var eliminato = await sender.Send(new EliminaMovimentoCommand(id), ct);

        return eliminato ? NoContent() : NotFound();
    }
}
