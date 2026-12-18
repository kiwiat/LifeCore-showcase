using LifeCore.BackgroundJobs;
using LifeCore.BackgroundJobs.DTOs;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.BackgroundJobs.Queries;
using LifeCore.BackgroundJobs.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Espone le informazioni relative ai background job applicativi.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/background-jobs")]
public class BackgroundJobsController(
    IBackgroundJobRegistry jobRegistry,
    ISender sender,
    IBackgroundJobRunner runner,
    BackgroundJobConfigurationService configurationService)
    : ControllerBase
{
    /// <summary>
    /// Restituisce lo stato corrente di tutti i background job.
    /// </summary>
    /// <returns>Stato dei background job registrati.</returns>
    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<BackgroundJobState>),
        StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<BackgroundJobState>> GetAll()
    {
        return Ok(jobRegistry.GetAll());
    }
    
    [HttpGet("{jobId}/executions")]
    [ProducesResponseType(
        typeof(List<BackgroundJobExecutionDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BackgroundJobExecutionDto>>> GetExecutions(
        string jobId,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var executions = await sender.Send(
            new GetBackgroundJobExecutionsQuery(
                jobId,
                limit),
            ct);

        return Ok(executions);
    }

    [HttpPost("{jobId}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Start(
        string jobId,
        CancellationToken ct)
    {
        await configurationService.EnableAsync(
            jobId,
            ct);

        jobRegistry.Enable(jobId);

        return NoContent();
    }

    [HttpPost("{jobId}/stop")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Stop(
        string jobId,
        CancellationToken ct)
    {
        await configurationService.DisableAsync(
            jobId,
            ct);

        jobRegistry.Disable(jobId);

        return NoContent();
    }
    [HttpPost("{jobId}/run")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Run(
        string jobId,
        CancellationToken ct)
    {
        try
        {
            await runner.RunAsync(jobId, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }
    /// <summary>
    /// Recupera le metriche aggregate di un background job.
    /// </summary>
    /// <param name="jobId">Identificativo del background job.</param>
    /// <param name="ct">Token di cancellazione della richiesta.</param>
    /// <returns>
    /// Metriche aggregate del background job richiesto.
    /// </returns>
    [HttpGet("{jobId}/metrics")]
    [ProducesResponseType(
        typeof(BackgroundJobMetricsDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BackgroundJobMetricsDto>> GetMetrics(
        string jobId,
        CancellationToken ct)
    {
        var metrics = await sender.Send(
            new GetBackgroundJobMetricsQuery(jobId),
            ct);

        if (metrics is null)
        {
            return NotFound();
        }

        return Ok(metrics);
    }
}