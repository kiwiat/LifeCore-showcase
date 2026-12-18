using LifeCore.Features.Fatture.Queries;
using LifeCore.Features.FattureLuce.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Gestisce le operazioni sulle fatture.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin,Ospite")]
[Route("api/fatture")]
public class FattureController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Restituisce le fatture applicando i filtri e l'ordinamento richiesti.
    /// </summary>
    /// <param name="query">
    /// Filtri e ordinamento da applicare al recupero delle fatture.
    /// </param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <returns>Elenco delle fatture filtrate e ordinate.</returns>
    /// <response code="200">
    /// Elenco delle fatture restituito correttamente.
    /// </response>
    [HttpGet]
    [ProducesResponseType(
        typeof(List<FatturaDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FatturaDto>>> GetAll(
        [FromQuery] GetFattureQuery query,
        CancellationToken ct)
    {
        return Ok(await sender.Send(query, ct));
    }

    /// <summary>
    /// Crea una nuova fattura.
    /// </summary>
    /// <param name="command">Dati della fattura da creare.</param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <returns>L'identificativo della fattura appena creata.</returns>
    /// <response code="201">Fattura creata correttamente.</response>
    /// <response code="400">I dati della fattura non sono validi.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crea(
        CreaFatturaCommand command,
        CancellationToken ct)
    {
        var id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetAll), new { id }, new { id });
    }

    /// <summary>
    /// Modifica una fattura esistente.
    /// </summary>
    /// <param name="id">Identificativo della fattura da modificare.</param>
    /// <param name="command">Nuovi dati della fattura.</param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <response code="204">Fattura modificata correttamente.</response>
    /// <response code="404">Fattura non trovata.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modifica(
        int id,
        ModificaFatturaCommand command,
        CancellationToken ct)
    {
        var trovata = await sender.Send(
            new ModificaFatturaCommand(
                id,
                command.Importo,
                command.DataEmissione,
                command.DataScadenza,
                command.Pagata,
                command.Note,
                command.MeseRiferimento,
                command.Tipo),
            ct);

        return trovata ? NoContent() : NotFound();
    }

    /// <summary>
    /// Segna una fattura come pagata.
    /// </summary>
    /// <param name="id">Identificativo della fattura da pagare.</param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <response code="204">Fattura segnata come pagata.</response>
    /// <response code="404">Fattura non trovata.</response>
    /// <response code="409">La fattura risulta già pagata.</response>
    [HttpPost("{id:int}/paga")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Paga(
        int id,
        CancellationToken ct)
    {
        var esito = await sender.Send(
            new PagaFatturaCommand(id),
            ct);

        return esito switch
        {
            PagaFatturaEsito.Pagata => NoContent(),

            PagaFatturaEsito.GiaPagata =>
                Conflict(new
                {
                    messaggio = "La fattura è già stata pagata."
                }),

            _ => NotFound()
        };
    }

    /// <summary>
    /// Elimina una fattura.
    /// </summary>
    /// <param name="id">Identificativo della fattura da eliminare.</param>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <response code="204">Fattura eliminata correttamente.</response>
    /// <response code="404">Fattura non trovata.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Elimina(
        int id,
        CancellationToken ct)
    {
        var eliminata = await sender.Send(
            new EliminaFatturaCommand(id),
            ct);

        return eliminata ? NoContent() : NotFound();
    }
}