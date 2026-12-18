using System.Text.Json;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Health;
using LifeCoreTests.Features.Movimenti;
using LifeCoreTests.Features.Ricorrenze;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeCoreTests.Health;

public class HealthCheckTests
{
    private static readonly HealthCheckContext Contesto = new();

    /// <summary>
    /// Context già eliminato: ogni accesso al database lancia un'eccezione.
    /// </summary>
    private static AppDbContext DbNonDisponibile()
    {
        AppDbContext db = MovimentiTestDb.Crea();
        db.Dispose();
        return db;
    }

    #region Database, Fatture, Candidature

    /// <summary>
    /// Verifica che i controlli sul database siano sani quando il database risponde.
    /// </summary>
    [Fact]
    public async Task DatabaseFattureCandidature_DatabaseDisponibile_Healthy()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Assert.Equal(HealthStatus.Healthy, (await new DatabaseHealthCheck(db).CheckHealthAsync(Contesto)).Status);
        Assert.Equal(HealthStatus.Healthy, (await new FattureHealthCheck(db).CheckHealthAsync(Contesto)).Status);
        Assert.Equal(HealthStatus.Healthy, (await new CandidatureHealthCheck(db).CheckHealthAsync(Contesto)).Status);
    }

    /// <summary>
    /// Verifica che un errore del database renda i controlli Unhealthy,
    /// conservando l'eccezione invece di propagarla.
    /// </summary>
    [Fact]
    public async Task DatabaseFattureCandidature_DatabaseInErrore_Unhealthy()
    {
        IHealthCheck[] controlli =
        [
            new DatabaseHealthCheck(DbNonDisponibile()),
            new FattureHealthCheck(DbNonDisponibile()),
            new CandidatureHealthCheck(DbNonDisponibile()),
            new BackupHealthCheck(DbNonDisponibile(), TimeProvider.System)
        ];

        foreach (var controllo in controlli)
        {
            HealthCheckResult result = await controllo.CheckHealthAsync(Contesto);

            Assert.Equal(HealthStatus.Unhealthy, result.Status);
            Assert.NotNull(result.Exception);
        }
    }

    #endregion

    #region Backup

    private static async Task<HealthCheckResult> BackupAsync(
        bool? abilitato,
        DateTimeOffset? ultimoBackupRiuscito = null)
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        if (abilitato.HasValue)
        {
            db.BackgroundJobs.Add(new BackgroundJob
            {
                Id = "database-backup",
                Name = "Database Backup",
                Description = "Backup",
                Interval = TimeSpan.FromHours(24),
                IsEnabled = abilitato.Value
            });
        }

        // Un backup fallito più recente non deve contare.
        db.BackgroundJobExecutions.Add(new BackgroundJobExecution
        {
            JobId = "database-backup",
            StartedAt = new DateTimeOffset(2026, 10, 21, 11, 0, 0, TimeSpan.Zero),
            CompletedAt = new DateTimeOffset(2026, 10, 21, 11, 1, 0, TimeSpan.Zero),
            Success = false
        });

        if (ultimoBackupRiuscito.HasValue)
        {
            db.BackgroundJobExecutions.Add(new BackgroundJobExecution
            {
                JobId = "database-backup",
                StartedAt = ultimoBackupRiuscito.Value.AddMinutes(-1),
                CompletedAt = ultimoBackupRiuscito,
                Success = true
            });
        }

        await db.SaveChangesAsync();

        return await new BackupHealthCheck(db, RicorrenzeServiceTests.Oggi(2026, 10, 21)).CheckHealthAsync(Contesto);
    }

    /// <summary>
    /// Verifica tutti gli esiti del controllo del backup.
    /// L'orologio dei test è fermo al 21/10/2026 alle 12:00 UTC.
    /// </summary>
    [Fact]
    public async Task Backup_EsitiInBaseAJobEUltimaEsecuzione()
    {
        Assert.Equal(HealthStatus.Unhealthy, (await BackupAsync(abilitato: null)).Status);
        Assert.Equal(HealthStatus.Healthy, (await BackupAsync(abilitato: false)).Status);
        Assert.Equal(HealthStatus.Unhealthy, (await BackupAsync(abilitato: true)).Status);

        var vecchio = await BackupAsync(true, new DateTimeOffset(2026, 10, 19, 12, 0, 0, TimeSpan.Zero));
        Assert.Equal(HealthStatus.Degraded, vecchio.Status);
        Assert.Contains("48,0", vecchio.Description!.Replace('.', ','));

        var recente = await BackupAsync(true, new DateTimeOffset(2026, 10, 21, 10, 0, 0, TimeSpan.Zero));
        Assert.Equal(HealthStatus.Healthy, recente.Status);
        Assert.Contains("120", recente.Description);
    }

    #endregion

    #region Background jobs

    /// <summary>
    /// Verifica gli esiti del controllo dei background job:
    /// nessun job, tutti senza errori, almeno uno con errore.
    /// </summary>
    [Fact]
    public async Task BackgroundJobs_EsitiInBaseAiJob()
    {
        BackgroundJobRegistry registry = new();
        BackgroundJobsHealthCheck check = new(registry);

        Assert.Equal(HealthStatus.Unhealthy, (await check.CheckHealthAsync(Contesto)).Status);

        registry.Register("log-cleanup", "Log Cleanup", "Pulizia", TimeSpan.FromMinutes(1));
        registry.Register("ricorrenze", "Ricorrenze", "Ricorrenze", TimeSpan.FromHours(1));

        var sano = await check.CheckHealthAsync(Contesto);
        Assert.Equal(HealthStatus.Healthy, sano.Status);
        Assert.Equal("2 background job registrati.", sano.Description);

        registry.MarkFailed("ricorrenze", DateTimeOffset.UtcNow, 10, DateTimeOffset.UtcNow, "boom");

        var degradato = await check.CheckHealthAsync(Contesto);
        Assert.Equal(HealthStatus.Degraded, degradato.Status);
        Assert.Equal("Background job con errori: Ricorrenze.", degradato.Description);
    }

    #endregion

    #region Response writer

    /// <summary>
    /// Verifica il JSON scritto dall'endpoint /health.
    /// </summary>
    [Fact]
    public async Task ResponseWriter_ScriveStatoEControlli()
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();

        HealthReport report = new(
            new Dictionary<string, HealthReportEntry>
            {
                ["database"] = new(HealthStatus.Healthy, "Database raggiungibile.", TimeSpan.FromMilliseconds(5), null, null),
                ["backup"] = new(HealthStatus.Degraded, "Vecchio.", TimeSpan.FromMilliseconds(2), null, null)
            },
            TimeSpan.FromMilliseconds(7));

        await HealthCheckResponseWriter.WriteResponseAsync(context, report);

        context.Response.Body.Position = 0;
        using JsonDocument json = await JsonDocument.ParseAsync(context.Response.Body);

        Assert.Equal("application/json", context.Response.ContentType);
        Assert.Equal("Degraded", json.RootElement.GetProperty("status").GetString());

        JsonElement database = json.RootElement.GetProperty("checks").GetProperty("database");
        Assert.Equal("Healthy", database.GetProperty("status").GetString());
        Assert.Equal("Database raggiungibile.", database.GetProperty("description").GetString());
        Assert.Equal(5, database.GetProperty("durationMs").GetDouble());
    }

    #endregion
}
