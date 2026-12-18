using LifeCore.BackgroundJobs.Queries;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCoreTests.Features.Movimenti;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LifeCoreTests.BackgroundJobs;

public class BackgroundJobInfrastructureTests
{
    private static BackgroundJobExecution Esecuzione(int minuto, bool? riuscita, long? durata) => new()
    {
        JobId = "log-cleanup",
        StartedAt = new DateTimeOffset(2026, 10, 21, 10, minuto, 0, TimeSpan.Zero),
        CompletedAt = riuscita is null ? null : new DateTimeOffset(2026, 10, 21, 10, minuto, 1, TimeSpan.Zero),
        Success = riuscita,
        DurationMs = durata
    };

    #region Registry

    /// <summary>
    /// Verifica il ciclo di vita di un job nel registry:
    /// avvio, completamento, fallimento, rilascio, abilitazione.
    /// </summary>
    [Fact]
    public void Registry_CicloDiVitaDelJob()
    {
        BackgroundJobRegistry registry = new();
        registry.Register("job", "Job", "Descrizione", TimeSpan.FromMinutes(5));

        var stato = registry.GetAll().Single();
        Assert.False(stato.IsEnabled);

        registry.InitializeState("job", true, false, null, null, 3, "vecchio errore");
        Assert.True(stato.IsEnabled);
        Assert.Equal("vecchio errore", stato.LastError);

        Assert.True(registry.TryStart("job"));
        Assert.False(registry.TryStart("job"));

        var adesso = DateTimeOffset.UtcNow;
        registry.MarkStarted("job", adesso);
        Assert.Null(stato.LastError);
        Assert.Equal(adesso, stato.LastStartedAt);

        registry.MarkCompleted("job", adesso, 10, adesso.AddMinutes(5));
        Assert.False(stato.IsRunning);
        Assert.True(stato.LastSuccess);
        Assert.Equal(adesso.AddMinutes(5), stato.NextRunAt);

        Assert.True(registry.TryStart("job"));
        registry.MarkFailed("job", adesso, 20, adesso.AddMinutes(1), "boom");
        Assert.False(stato.LastSuccess);
        Assert.Equal("boom", stato.LastError);

        Assert.True(registry.TryStart("job"));
        registry.Release("job");
        Assert.False(stato.IsRunning);

        registry.SetNextRun("job", adesso.AddHours(1));
        Assert.Equal(adesso.AddHours(1), stato.NextRunAt);

        registry.Disable("job");
        Assert.False(stato.IsEnabled);
        registry.Enable("job");
        Assert.True(stato.IsEnabled);
    }

    /// <summary>
    /// Verifica che non si possa registrare due volte lo stesso job
    /// né usare un job mai registrato.
    /// </summary>
    [Fact]
    public void Registry_JobDuplicatoOInesistente_LanciaErrore()
    {
        BackgroundJobRegistry registry = new();
        registry.Register("job", "Job", "Descrizione", TimeSpan.FromMinutes(5));

        Assert.Throws<InvalidOperationException>(() => registry.Register("job", "Job", "Descrizione", TimeSpan.FromMinutes(5)));
        Assert.Throws<InvalidOperationException>(() => registry.TryStart("inesistente"));
    }

    #endregion

    #region Servizi di configurazione ed esecuzione

    /// <summary>
    /// Verifica abilitazione e disabilitazione salvate nel database,
    /// e l'errore per un job non configurato.
    /// </summary>
    [Fact]
    public async Task Configurazione_AbilitaDisabilita()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.BackgroundJobs.Add(new BackgroundJob { Id = "job", Name = "Job", Description = "Job", Interval = TimeSpan.FromMinutes(1) });
        await db.SaveChangesAsync();

        BackgroundJobConfigurationService service = new(db);

        await service.EnableAsync("job");
        Assert.True((await db.BackgroundJobs.FindAsync("job"))!.IsEnabled);

        await service.DisableAsync("job");
        Assert.False((await db.BackgroundJobs.FindAsync("job"))!.IsEnabled);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnableAsync("inesistente"));
        Assert.Equal("Il background job 'inesistente' non è configurato.", ex.Message);
    }

    /// <summary>
    /// Verifica che lo storico registri avvio, completamento e fallimento.
    /// </summary>
    [Fact]
    public async Task Esecuzioni_RegistraAvvioCompletamentoEFallimento()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        BackgroundJobExecutionService service = new(db);
        var adesso = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

        int riuscita = await service.StartAsync("job", adesso, manual: true, CancellationToken.None);
        await service.CompleteAsync(riuscita, adesso.AddSeconds(1), 1000, CancellationToken.None);

        int fallita = await service.StartAsync("job", adesso, manual: false, CancellationToken.None);
        await service.FailAsync(fallita, adesso.AddSeconds(2), 2000, "boom", CancellationToken.None);

        var esecuzioni = await db.BackgroundJobExecutions.OrderBy(e => e.Id).ToListAsync();

        Assert.True(esecuzioni[0].Success);
        Assert.True(esecuzioni[0].Manual);
        Assert.Equal(1000, esecuzioni[0].DurationMs);
        Assert.False(esecuzioni[1].Success);
        Assert.Equal("boom", esecuzioni[1].Error);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CompleteAsync(999, adesso, 1, CancellationToken.None));
    }

    #endregion

    #region Query

    /// <summary>
    /// Verifica che lo storico sia del solo job richiesto, dal più recente,
    /// e che il limite venga riportato tra 1 e 100.
    /// </summary>
    [Fact]
    public async Task GetExecutions_FiltraOrdinaELimita()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.BackgroundJobExecutions.AddRange(
            Esecuzione(1, true, 10),
            Esecuzione(2, false, 20),
            new BackgroundJobExecution { JobId = "altro", StartedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        GetBackgroundJobExecutionsHandler handler = new(db);

        var tutte = await handler.Handle(new GetBackgroundJobExecutionsQuery("log-cleanup"), CancellationToken.None);
        Assert.Equal([20L, 10L], tutte.Select(e => e.DurationMs!.Value));

        Assert.Single(await handler.Handle(new GetBackgroundJobExecutionsQuery("log-cleanup", 0), CancellationToken.None));
    }

    /// <summary>
    /// Verifica le metriche: conteggi, tasso di successo e durate,
    /// ignorando le esecuzioni ancora in corso; null se il job non è mai stato eseguito.
    /// </summary>
    [Fact]
    public async Task GetMetrics_CalcolaStatistiche()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        GetBackgroundJobMetricsHandler handler = new(db);

        Assert.Null(await handler.Handle(new GetBackgroundJobMetricsQuery("log-cleanup"), CancellationToken.None));

        db.BackgroundJobExecutions.AddRange(
            Esecuzione(1, true, 10),
            Esecuzione(2, true, 30),
            Esecuzione(3, false, 20),
            Esecuzione(4, null, null));
        await db.SaveChangesAsync();

        var metriche = await handler.Handle(new GetBackgroundJobMetricsQuery("log-cleanup"), CancellationToken.None);

        Assert.NotNull(metriche);
        Assert.Equal(4, metriche.TotalExecutions);
        Assert.Equal(2, metriche.SuccessfulExecutions);
        Assert.Equal(1, metriche.FailedExecutions);
        Assert.Equal(50, metriche.SuccessRate);
        Assert.Equal(20, metriche.AverageDurationMs);
        Assert.Equal(10, metriche.MinDurationMs);
        Assert.Equal(30, metriche.MaxDurationMs);
        Assert.Equal(new DateTimeOffset(2026, 10, 21, 10, 4, 0, TimeSpan.Zero), metriche.LastExecutionAt);
    }

    #endregion

    #region Initializer

    /// <summary>
    /// Verifica che alla prima avvio vengano creati i tre job,
    /// con solo "ricorrenze" abilitato.
    /// </summary>
    [Fact]
    public async Task Initializer_PrimoAvvio_CreaJob()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        BackgroundJobRegistry registry = new();

        await new BackgroundJobInitializer(db, registry).InitializeAsync();

        var jobs = await db.BackgroundJobs.OrderBy(j => j.Id).ToListAsync();

        Assert.Equal(["database-backup", "log-cleanup", "ricorrenze"], jobs.Select(j => j.Id));
        Assert.Equal([false, false, true], jobs.Select(j => j.IsEnabled));
        Assert.Equal(3, registry.GetAll().Count);
        Assert.All(registry.GetAll(), j => Assert.NotNull(j.NextRunAt));
    }

    /// <summary>
    /// Verifica che ai riavvii valga lo stato salvato e che la prossima
    /// esecuzione parta dall'ultima completata.
    /// </summary>
    [Fact]
    public async Task Initializer_Riavvio_UsaStatoEStoricoSalvati()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.BackgroundJobs.Add(new BackgroundJob
        {
            Id = "log-cleanup",
            Name = "Log Cleanup",
            Description = "Pulizia",
            Interval = TimeSpan.FromMinutes(1),
            IsEnabled = true
        });
        db.BackgroundJobExecutions.Add(Esecuzione(30, false, 5));
        await db.SaveChangesAsync();

        BackgroundJobRegistry registry = new();
        await new BackgroundJobInitializer(db, registry).InitializeAsync();

        var stato = registry.GetAll().Single(j => j.Id == "log-cleanup");

        Assert.True(stato.IsEnabled);
        Assert.False(stato.LastSuccess);
        Assert.Equal(new DateTimeOffset(2026, 10, 21, 10, 31, 1, TimeSpan.Zero), stato.NextRunAt);
    }

    #endregion

    #region Runner

    /// <summary>
    /// Verifica l'esecuzione manuale riuscita di pulizia log e ricorrenze:
    /// storico salvato come manuale e stato aggiornato.
    /// </summary>
    [Theory]
    [InlineData("log-cleanup")]
    [InlineData("ricorrenze")]
    public async Task Runner_JobSupportato_RegistraSuccesso(string jobId)
    {
        await using JobsTestServices servizi = new();
        servizi.Registra(jobId, TimeSpan.FromMinutes(1));

        await using var scope = servizi.Provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<BackgroundJobRunner>().RunAsync(jobId, CancellationToken.None);

        var esecuzione = await servizi.DbAsync(db => db.BackgroundJobExecutions.SingleAsync());

        Assert.True(esecuzione.Success);
        Assert.True(esecuzione.Manual);

        var stato = servizi.Registry.GetAll().Single();
        Assert.True(stato.LastSuccess);
        Assert.False(stato.IsRunning);
    }

    /// <summary>
    /// Verifica che un job che fallisce (il backup non funziona senza SQL Server)
    /// venga registrato come fallito e l'errore propagato.
    /// </summary>
    [Fact]
    public async Task Runner_JobInErrore_RegistraFallimento()
    {
        const string jobId = "database-backup";
        await using JobsTestServices servizi = new();
        servizi.Registra(jobId, TimeSpan.FromMinutes(1));

        await using var scope = servizi.Provider.CreateAsyncScope();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<BackgroundJobRunner>().RunAsync(jobId, CancellationToken.None));

        var esecuzione = await servizi.DbAsync(db => db.BackgroundJobExecutions.SingleAsync());
        Assert.False(esecuzione.Success);
        Assert.NotNull(esecuzione.Error);

        var stato = servizi.Registry.GetAll().Single();
        Assert.False(stato.LastSuccess);
        Assert.False(stato.IsRunning);
    }

    /// <summary>
    /// Un id che non è tra i job supportati viene rifiutato prima di tutto: niente esecuzione registrata
    /// e, nel messaggio, nessuna traccia del testo ricevuto (finirebbe nei log).
    /// </summary>
    [Fact]
    public async Task Runner_JobNonSupportato_RifiutatoSenzaRegistrare()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra("sconosciuto", TimeSpan.FromMinutes(1));

        await using var scope = servizi.Provider.CreateAsyncScope();

        var errore = await Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<BackgroundJobRunner>()
                .RunAsync("sconosciuto\nRiga falsa nel log", CancellationToken.None));

        Assert.DoesNotContain("sconosciuto", errore.Message);
        Assert.Empty(await servizi.DbAsync(db => db.BackgroundJobExecutions.ToListAsync()));
        Assert.False(servizi.Registry.GetAll().Single().IsRunning);
    }

    /// <summary>
    /// Verifica che un job già in esecuzione non possa essere avviato di nuovo.
    /// </summary>
    [Fact]
    public async Task Runner_JobGiaInEsecuzione_LanciaErrore()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra("log-cleanup", TimeSpan.FromMinutes(1));
        servizi.Registry.TryStart("log-cleanup");

        await using var scope = servizi.Provider.CreateAsyncScope();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<BackgroundJobRunner>().RunAsync("log-cleanup", CancellationToken.None));

        Assert.Equal("Il background job 'log-cleanup' è già in esecuzione.", ex.Message);
    }

    #endregion
}
