using LifeCore.Features.Candidature.Commands;
using LifeCore.Features.Candidature.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Espone le operazioni relative alle candidature.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/candidature")]
public class CandidatureController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Recupera le candidature applicando eventuali filtri e ordinamento.
    /// </summary>
    /// <param name="query">Filtri e ordinamento da applicare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Elenco delle candidature.</returns>
    [HttpGet]
    [ProducesResponseType(
        typeof(List<CandidaturaDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CandidaturaDto>>> GetAll(
        [FromQuery] GetCandidatureQuery query,
        CancellationToken ct)
    {
        var candidature = await sender.Send(query, ct);

        return Ok(candidature);
    }
    
    /// <summary>
    /// Crea una nuova candidatura.
    /// </summary>
    /// <param name="command">Dati della candidatura da creare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Identificativo della candidatura creata.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<int>> Create(
        [FromBody] CreateCandidaturaCommand command,
        CancellationToken ct)
    {
        var id = await sender.Send(command, ct);

        return CreatedAtAction(
            nameof(GetAll),
            new { id },
            id);
    }
    
    /// <summary>
    /// Modifica una candidatura esistente.
    /// </summary>
    /// <param name="id">Identificativo della candidatura.</param>
    /// <param name="command">Dati aggiornati della candidatura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Risultato dell'operazione.</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCandidaturaCommand command,
        CancellationToken ct)
    {
        if (id != command.Id)
        {
            return BadRequest();
        }

        var aggiornata = await sender.Send(command, ct);

        if (!aggiornata)
        {
            return NotFound();
        }

        return NoContent();
    }
    
    /// <summary>
    /// Elimina una candidatura esistente.
    /// </summary>
    /// <param name="id">Identificativo della candidatura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Risultato dell'operazione.</returns>
    /// <summary>
    /// Restituisce la scheda di una candidatura, con l'annuncio e il diario.
    /// </summary>
    /// <response code="200">Scheda della candidatura.</response>
    /// <response code="404">Candidatura non trovata.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CandidaturaDettaglioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidaturaDettaglioDto>> Get(int id, CancellationToken ct)
    {
        var scheda = await sender.Send(new GetCandidaturaQuery(id), ct);

        return scheda is null ? NotFound() : Ok(scheda);
    }

    /// <summary>
    /// Aggiunge una voce al diario della candidatura.
    /// </summary>
    /// <response code="201">Voce aggiunta; il corpo è il suo identificativo.</response>
    /// <response code="400">Dati non validi.</response>
    /// <response code="404">Candidatura non trovata.</response>
    [HttpPost("{id:int}/eventi")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<int>> AggiungiEvento(
        int id,
        [FromBody] AggiungiEventoCandidaturaCommand command,
        CancellationToken ct)
    {
        if (id != command.CandidaturaId)
        {
            return BadRequest();
        }

        var eventoId = await sender.Send(command, ct);

        return eventoId is null
            ? NotFound()
            : CreatedAtAction(nameof(Get), new { id }, eventoId);
    }

    /// <summary>
    /// Elimina una voce del diario.
    /// </summary>
    /// <response code="204">Voce eliminata.</response>
    /// <response code="404">Voce non trovata.</response>
    [HttpDelete("eventi/{eventoId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminaEvento(int eventoId, CancellationToken ct)
    {
        return await sender.Send(new EliminaEventoCandidaturaCommand(eventoId), ct)
            ? NoContent()
            : NotFound();
    }

    /// <summary>
    /// Aggiunge una cosa da chiarire alla candidatura.
    /// </summary>
    /// <response code="201">Domanda aggiunta; il corpo è il suo identificativo.</response>
    /// <response code="400">Dati non validi.</response>
    /// <response code="404">Candidatura non trovata.</response>
    [HttpPost("{id:int}/domande")]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<int>> AggiungiDomanda(
        int id,
        [FromBody] AggiungiDomandaCandidaturaCommand command,
        CancellationToken ct)
    {
        if (id != command.CandidaturaId)
        {
            return BadRequest();
        }

        var domandaId = await sender.Send(command, ct);

        return domandaId is null
            ? NotFound()
            : CreatedAtAction(nameof(Get), new { id }, domandaId);
    }

    /// <summary>
    /// Segna una domanda come chiarita (o di nuovo aperta), con la risposta.
    /// </summary>
    /// <response code="204">Domanda aggiornata.</response>
    /// <response code="400">Dati non validi.</response>
    /// <response code="404">Domanda non trovata.</response>
    [HttpPut("domande/{domandaId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AggiornaDomanda(
        int domandaId,
        [FromBody] AggiornaDomandaCandidaturaCommand command,
        CancellationToken ct)
    {
        if (domandaId != command.Id)
        {
            return BadRequest();
        }

        return await sender.Send(command, ct) ? NoContent() : NotFound();
    }

    /// <summary>
    /// Elimina una domanda.
    /// </summary>
    /// <response code="204">Domanda eliminata.</response>
    /// <response code="404">Domanda non trovata.</response>
    [HttpDelete("domande/{domandaId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminaDomanda(int domandaId, CancellationToken ct)
    {
        return await sender.Send(new EliminaDomandaCandidaturaCommand(domandaId), ct)
            ? NoContent()
            : NotFound();
    }

    /// <summary>
    /// Le regole che segui nella ricerca di lavoro.
    /// </summary>
    /// <response code="200">Testo delle regole, vuoto se non ancora scritte.</response>
    [HttpGet("regole")]
    [ProducesResponseType(typeof(RegoleCandidatureDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<RegoleCandidatureDto>> GetRegole(CancellationToken ct)
    {
        return Ok(new RegoleCandidatureDto(await sender.Send(new GetRegoleCandidatureQuery(), ct)));
    }

    /// <summary>
    /// Salva le regole.
    /// </summary>
    /// <response code="204">Regole salvate.</response>
    /// <response code="400">Testo troppo lungo.</response>
    [HttpPut("regole")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SalvaRegole(
        [FromBody] SalvaRegoleCandidatureCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        var eliminata = await sender.Send(
            new DeleteCandidaturaCommand(id),
            ct);

        if (!eliminata)
        {
            return NotFound();
        }

        return NoContent();
    }
}