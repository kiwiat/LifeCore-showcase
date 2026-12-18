using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.Services;

/// <summary>
/// Inizializza lo stato dei background job a partire dalla configurazione
/// e dallo storico persistiti nel database.
/// </summary>
/// <param name="db">Context del database applicativo.</param>
/// <param name="jobRegistry">Registry dei background job.</param>
public class BackgroundJobInitializer(
    AppDbContext db,
    IBackgroundJobRegistry jobRegistry)
{
    /// <summary>
    /// Inizializza i background job previsti dall'applicazione.
    /// </summary>
    public async Task InitializeAsync(
        CancellationToken ct = default)
    {
        await RegistraJobAsync(
            "log-cleanup",
            "Log Cleanup",
            "Elimina i log applicativi più vecchi di sette giorni.",
            TimeSpan.FromMinutes(1),
            ct);

        await RegistraJobAsync(
            "database-backup",
            "Database Backup",
            "Esegue il backup del database LifeCoreDb.",
            TimeSpan.FromHours(24),
            ct);

        // Abilitato da subito: senza questo job le ricorrenze non registrano nulla.
        await RegistraJobAsync(
            "ricorrenze",
            "Ricorrenze",
            "Registra i movimenti delle ricorrenze arrivati a scadenza, recuperando quelli persi ad applicazione spenta.",
            TimeSpan.FromHours(1),
            ct,
            abilitatoDiDefault: true);
    }

    /// <summary>
    /// Registra un background job e inizializza il relativo stato runtime.
    /// </summary>
    /// <remarks>
    /// <paramref name="abilitatoDiDefault"/> vale solo alla prima registrazione:
    /// dopo conta lo stato salvato nel database.
    /// </remarks>
    private async Task RegistraJobAsync(
        string jobId,
        string nome,
        string descrizione,
        TimeSpan intervallo,
        CancellationToken ct,
        bool abilitatoDiDefault = false)
    {
        var configurazione = await db.BackgroundJobs
            .FirstOrDefaultAsync(
                j => j.Id == jobId,
                ct);

        if (configurazione is null)
        {
            configurazione = new BackgroundJob
            {
                Id = jobId,
                Name = nome,
                Description = descrizione,
                Interval = intervallo,
                IsEnabled = abilitatoDiDefault
            };

            db.BackgroundJobs.Add(configurazione);

            await db.SaveChangesAsync(ct);
        }

        jobRegistry.Register(
            configurazione.Id,
            configurazione.Name,
            configurazione.Description,
            configurazione.Interval);

        var ultimaEsecuzione = await db.BackgroundJobExecutions
            .AsNoTracking()
            .Where(e => e.JobId == jobId)
            .OrderByDescending(e => e.StartedAt)
            .FirstOrDefaultAsync(ct);

        jobRegistry.InitializeState(
            configurazione.Id,
            configurazione.IsEnabled,
            ultimaEsecuzione?.Success,
            ultimaEsecuzione?.StartedAt,
            ultimaEsecuzione?.CompletedAt,
            ultimaEsecuzione?.DurationMs,
            ultimaEsecuzione?.Error);

        if (ultimaEsecuzione?.CompletedAt is not null)
        {
            jobRegistry.SetNextRun(
                configurazione.Id,
                ultimaEsecuzione.CompletedAt.Value
                    .Add(configurazione.Interval));
        }
        else
        {
            jobRegistry.SetNextRun(
                configurazione.Id,
                DateTimeOffset.UtcNow.Add(
                    configurazione.Interval));
        }
    }
}