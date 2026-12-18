using LifeCore.BackgroundJobs;
using LifeCore.BackgroundJobs.DatabaseBackup.Services;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Data;
using LifeCore.Features.GestioneDb.Services;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Workers;

/// <summary>
/// Backup automatico (locale + copia cifrata nel cloud) quando l'ultimo riuscito
/// è più vecchio dell'intervallo del job (24 ore).
/// </summary>
/// <remarks>
/// I dati cambiano solo ad applicazione accesa: basta controllare all'avvio e poi ogni ora.
/// Se l'app resta spenta per giorni, il backup parte appena si riaccende.
/// Resta fermo finché questo computer non è allineato con il cloud (vedi <see cref="ControlloSincronizzazione.Sospende"/>):
/// il backup manuale invece si può sempre fare, è il modo di scegliere i dati di questo computer.
/// </remarks>
public class DatabaseBackupWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<DatabaseBackupWorker> logger,
    TimeProvider timeProvider,
    IBackgroundJobRegistry jobRegistry)
    : JobWorker(JobId, scopeFactory, logger, timeProvider, jobRegistry)
{
    public const string JobId = "database-backup";

    private static readonly TimeSpan OgniOra = TimeSpan.FromHours(1);

    protected override TimeSpan IntervalloControllo(BackgroundJobState job) =>
        job.Interval < OgniOra ? job.Interval : OgniOra;

    protected override async Task<bool> DeveEseguireAsync(IServiceProvider services, BackgroundJobState job, CancellationToken ct)
    {
        var ultimoRiuscito = await services.GetRequiredService<AppDbContext>().BackgroundJobExecutions
            .Where(e => e.JobId == JobId && e.Success == true)
            .MaxAsync(e => e.CompletedAt, ct);

        if (ultimoRiuscito is not null && TimeProvider.GetUtcNow() - ultimoRiuscito.Value < job.Interval)
            return false;

        // Un backup automatico di dati non allineati sembrerebbe la versione più recente all'altro computer.
        var sospese = await services.GetRequiredService<ControlloSincronizzazione>().ModificheSospeseAsync(ct);

        if (sospese is null)
            return true;

        logger.LogWarning(
            "Backup automatico sospeso: database non allineato con Drive ({Stato}). Scegli da Gestione Database se ripristinare o fare un backup.",
            sospese);

        return false;
    }

    protected override Task EseguiLavoroAsync(IServiceProvider services, CancellationToken ct) =>
        services.GetRequiredService<DatabaseBackupService>().BackupAsync("job", ct);
}
