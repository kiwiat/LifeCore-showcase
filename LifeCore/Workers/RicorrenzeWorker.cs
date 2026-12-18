using LifeCore.BackgroundJobs;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Features.Ricorrenze.Services;

namespace LifeCore.Workers;

/// <summary>
/// Registra periodicamente i movimenti delle ricorrenze arrivati a scadenza,
/// partendo subito all'avvio per recuperare quelli persi ad applicazione spenta.
/// </summary>
/// <remarks>
/// Resta fermo finché questo computer non è allineato con il cloud (vedi <see cref="ControlloSincronizzazione.Sospende"/>):
/// l'altro computer potrebbe aver già registrato le stesse scadenze.
/// </remarks>
public class RicorrenzeWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<RicorrenzeWorker> logger,
    TimeProvider timeProvider,
    IBackgroundJobRegistry jobRegistry)
    : JobWorker(JobId, scopeFactory, logger, timeProvider, jobRegistry)
{
    public const string JobId = "ricorrenze";

    protected override async Task<bool> DeveEseguireAsync(IServiceProvider services, BackgroundJobState job, CancellationToken ct)
    {
        var sospese = await services.GetRequiredService<ControlloSincronizzazione>().ModificheSospeseAsync(ct);

        if (sospese is null)
            return true;

        logger.LogWarning(
            "Ricorrenze sospese: database non allineato con Drive ({Stato}). Ripristina il backup o eseguine uno da Gestione Database.",
            sospese);

        return false;
    }

    protected override async Task EseguiLavoroAsync(IServiceProvider services, CancellationToken ct)
    {
        var esito = await services.GetRequiredService<RicorrenzeService>().GeneraAsync(ct);

        if (esito.MovimentiRegistrati > 0 || esito.DaConfermare > 0)
        {
            logger.LogInformation(
                "Ricorrenze: {Registrati} movimenti registrati, {DaConfermare} da confermare.",
                esito.MovimentiRegistrati,
                esito.DaConfermare);
        }
    }
}
