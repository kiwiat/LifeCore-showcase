using LifeCore.Features.Auto.Commands;
using LifeCore.Features.Auto.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Veicoli: dati, chilometraggio, interventi (tagliandi, revisioni, assicurazione, bollo),
/// controlli e oggetti a bordo. Riservato all'Admin.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/veicoli")]
public class VeicoliController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<VeicoloDto>>> GetAll(CancellationToken ct) =>
        Ok(await sender.Send(new GetVeicoliQuery(), ct));

    /// <summary>
    /// Tutto quello che serve alla dashboard del veicolo, scadenze comprese.
    /// </summary>
    [HttpGet("{id:int}/dashboard")]
    public async Task<ActionResult<DashboardVeicoloDto>> GetDashboard(int id, CancellationToken ct) =>
        await sender.Send(new GetDashboardVeicoloQuery(id), ct) is { } dashboard ? Ok(dashboard) : NotFound();

    [HttpGet("{id:int}/statistiche")]
    public async Task<ActionResult<StatisticheVeicoloDto>> GetStatistiche(int id, CancellationToken ct) =>
        await sender.Send(new GetStatisticheVeicoloQuery(id), ct) is { } statistiche ? Ok(statistiche) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Crea(SalvaVeicoloCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { Id = null }, ct) });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Modifica(int id, SalvaVeicoloCommand command, CancellationToken ct) =>
        await sender.Send(command with { Id = id }, ct) is null ? NotFound() : NoContent();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Elimina(int id, CancellationToken ct) =>
        await sender.Send(new EliminaVeicoloCommand(id), ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/km")]
    public async Task<IActionResult> AggiungiKm(int id, AggiungiLetturaKmCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { VeicoloId = id }, ct) });

    [HttpDelete("km/{letturaId:int}")]
    public async Task<IActionResult> EliminaKm(int letturaId, CancellationToken ct) =>
        await sender.Send(new EliminaLetturaKmCommand(letturaId), ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/interventi")]
    public async Task<IActionResult> CreaIntervento(int id, SalvaInterventoCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { Id = null, VeicoloId = id }, ct) });

    [HttpPut("{id:int}/interventi/{interventoId:int}")]
    public async Task<IActionResult> ModificaIntervento(int id, int interventoId, SalvaInterventoCommand command, CancellationToken ct) =>
        await sender.Send(command with { Id = interventoId, VeicoloId = id }, ct) is null ? NotFound() : NoContent();

    [HttpDelete("interventi/{interventoId:int}")]
    public async Task<IActionResult> EliminaIntervento(int interventoId, CancellationToken ct) =>
        await sender.Send(new EliminaInterventoCommand(interventoId), ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/voci-controllo")]
    public async Task<IActionResult> CreaVoce(int id, SalvaVoceControlloCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { Id = null, VeicoloId = id }, ct) });

    [HttpPut("{id:int}/voci-controllo/{voceId:int}")]
    public async Task<IActionResult> ModificaVoce(int id, int voceId, SalvaVoceControlloCommand command, CancellationToken ct) =>
        await sender.Send(command with { Id = voceId, VeicoloId = id }, ct) is null ? NotFound() : NoContent();

    [HttpDelete("voci-controllo/{voceId:int}")]
    public async Task<IActionResult> EliminaVoce(int voceId, CancellationToken ct) =>
        await sender.Send(new EliminaVoceControlloCommand(voceId), ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/controlli")]
    public async Task<IActionResult> RegistraControllo(int id, RegistraControlloCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { VeicoloId = id }, ct) });

    [HttpDelete("controlli/{controlloId:int}")]
    public async Task<IActionResult> EliminaControllo(int controlloId, CancellationToken ct) =>
        await sender.Send(new EliminaControlloCommand(controlloId), ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/oggetti")]
    public async Task<IActionResult> CreaOggetto(int id, SalvaOggettoCommand command, CancellationToken ct) =>
        Ok(new { id = await sender.Send(command with { Id = null, VeicoloId = id }, ct) });

    [HttpPut("{id:int}/oggetti/{oggettoId:int}")]
    public async Task<IActionResult> ModificaOggetto(int id, int oggettoId, SalvaOggettoCommand command, CancellationToken ct) =>
        await sender.Send(command with { Id = oggettoId, VeicoloId = id }, ct) is null ? NotFound() : NoContent();

    [HttpDelete("oggetti/{oggettoId:int}")]
    public async Task<IActionResult> EliminaOggetto(int oggettoId, CancellationToken ct) =>
        await sender.Send(new EliminaOggettoCommand(oggettoId), ct) ? NoContent() : NotFound();
}
