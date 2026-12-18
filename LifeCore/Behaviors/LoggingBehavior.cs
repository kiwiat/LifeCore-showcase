using System.Diagnostics;
using LifeCore.Diagnostics;
using MediatR;

namespace LifeCore.Behaviors;

/// <summary>
/// Registra l'inizio, il completamento e gli eventuali errori delle richieste MediatR.
/// </summary>
public class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>
    /// Esegue la richiesta registrandone il tipo, la durata e gli eventuali errori.
    /// </summary>
    /// <param name="request">Richiesta MediatR da elaborare.</param>
    /// <param name="next">Delegato che esegue il comportamento successivo nella pipeline.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>La risposta prodotta dal successivo comportamento della pipeline.</returns>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var nome = typeof(TRequest).Name;

        // Span dedicato alla richiesta: nella trace compare tra la chiamata HTTP e le query SQL.
        using var activity = LifeCoreTelemetry.Source.StartActivity(nome);
        activity?.SetTag("mediatr.request", nome);

        logger.LogInformation(
            "Inizio elaborazione {Richiesta}",
            nome);

        var sw = Stopwatch.StartNew();

        try
        {
            var risposta = await next(ct);

            logger.LogInformation(
                "Completata elaborazione {Richiesta} in {DurataMs} ms",
                nome,
                sw.ElapsedMilliseconds);

            return risposta;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddException(ex);

            logger.LogError(
                ex,
                "Errore durante l'elaborazione di {Richiesta} dopo {DurataMs} ms",
                nome,
                sw.ElapsedMilliseconds);

            throw;
        }
    }
}