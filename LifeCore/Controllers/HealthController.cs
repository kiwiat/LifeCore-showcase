using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Controllers;

/// <summary>
/// Espone lo stato di salute della piattaforma.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/health")]
public class HealthController(
    HealthCheckService healthCheckService) : ControllerBase
{
    /// <summary>
    /// Esegue tutti gli health check della piattaforma.
    /// </summary>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Stato corrente della piattaforma.</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetHealth(
        CancellationToken ct)
    {
        var report = await healthCheckService.CheckHealthAsync(ct);

        var response = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    durationMs = entry.Value.Duration.TotalMilliseconds
                })
        };

        return report.Status == HealthStatus.Healthy
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}