using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Features.GestioneDb.Queries;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Workers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Stato del database, dei backup e della sincronizzazione tra computer. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/gestione-db")]
public class GestioneDbController(
    ISender sender,
    IBackgroundJobRunner runner,
    IBackgroundJobRegistry jobRegistry) : ControllerBase
{
    /// <summary>
    /// Restituisce lo stato per la pagina Gestione Database.
    /// </summary>
    /// <response code="200">Stato calcolato correttamente.</response>
    [HttpGet("stato")]
    [ProducesResponseType(typeof(StatoGestioneDbDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StatoGestioneDbDto>> GetStato(CancellationToken ct)
    {
        return Ok(await sender.Send(new GetStatoGestioneDbQuery(), ct));
    }

    /// <summary>
    /// Esegue subito un backup (locale + copia cifrata nel cloud), registrato nello storico del job.
    /// </summary>
    /// <response code="204">Backup completato.</response>
    /// <response code="409">Un backup è già in corso.</response>
    /// <response code="500">Backup non riuscito; il motivo è nel dettaglio.</response>
    [HttpPost("backup")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EseguiBackup(CancellationToken ct)
    {
        if (jobRegistry.GetAll().Any(j => j.Id == DatabaseBackupWorker.JobId && j.IsRunning))
            return Conflict(new ProblemDetails { Title = "Un backup è già in corso." });

        try
        {
            await runner.RunAsync(DatabaseBackupWorker.JobId, ct);
            return NoContent();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Problem(title: "Backup non riuscito", detail: ex.Message);
        }
    }

    /// <summary>
    /// Sincronizza subito la cartella cloud con Drive dove lo fa rclone (Linux);
    /// con Google Drive per desktop (macOS) non c'è niente da fare.
    /// </summary>
    /// <response code="200">Esito: eseguita o no, ed eventuale errore.</response>
    [HttpPost("sincronizza")]
    [ProducesResponseType(typeof(EsitoSincronizzazioneDrive), StatusCodes.Status200OK)]
    public async Task<ActionResult<EsitoSincronizzazioneDrive>> Sincronizza(
        [FromServices] SincronizzazioneDrive sincronizzazione,
        CancellationToken ct)
    {
        return Ok(await sincronizzazione.SincronizzaAsync(ct));
    }

    /// <summary>
    /// Sostituisce il database con un backup cifrato del cloud, dopo averne salvato una copia di sicurezza.
    /// I job che scrivono nel database restano fermi per tutta la durata.
    /// </summary>
    /// <response code="200">Ripristino completato.</response>
    /// <response code="409">Un job sta lavorando sul database: riprovare tra poco.</response>
    /// <response code="500">Ripristino non riuscito; il motivo è nel dettaglio.</response>
    [HttpPost("ripristino")]
    [ProducesResponseType(typeof(EsitoRipristino), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Ripristina(
        RichiestaRipristino richiesta,
        [FromServices] RipristinoService ripristino,
        CancellationToken ct)
    {
        try
        {
            return Ok(await ripristino.RipristinaAsync(richiesta.File, ct));
        }
        catch (RipristinoInConflittoException ex)
        {
            return Conflict(new ProblemDetails { Title = "Ripristino non possibile ora", Detail = ex.Message });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Problem(title: "Ripristino non riuscito", detail: ex.Message);
        }
    }
}
