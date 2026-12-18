using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCore.Health;

/// <summary>
/// Costruisce una risposta JSON dettagliata per gli Health Checks.
/// </summary>
public static class HealthCheckResponseWriter
{
    /// <summary>
    /// Scrive il risultato degli Health Checks in formato JSON.
    /// </summary>
    /// <param name="context">Contesto HTTP della richiesta.</param>
    /// <param name="report">Report degli Health Checks.</param>
    public static async Task WriteResponseAsync(
        HttpContext context,
        HealthReport report)
    {
        context.Response.ContentType = "application/json";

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

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response));
    }
}