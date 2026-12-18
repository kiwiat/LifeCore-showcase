using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Configurazione comune a tutti i servizi LifeCore orchestrati da Aspire.
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Percorsi esclusi dalle trace: asset statici e circuito SignalR di Blazor
    /// genererebbero solo rumore nella dashboard.
    /// </summary>
    private static readonly string[] PercorsiIgnorati =
    [
        "/_framework",
        "/_blazor",
        "/_content"
    ];

    /// <summary>
    /// Registra OpenTelemetry (log, metriche e trace) per il servizio corrente.
    /// I dati vengono esportati solo se è configurato un endpoint OTLP,
    /// come avviene quando il servizio viene avviato dall'AppHost di Aspire.
    /// </summary>
    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services
            .AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context =>
                        !PercorsiIgnorati.Any(percorso =>
                            context.Request.Path.StartsWithSegments(percorso)))
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation());

        if (!string.IsNullOrWhiteSpace(
                builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }

        return builder;
    }
}
