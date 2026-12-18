using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Domain.Entities;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Services;
using LifeCore.Workers;
using LifeCoreTests.BackgroundJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LifeCoreTests.Workers;

public class WorkersTests
{
    private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Aspetta che una condizione diventi vera: i worker girano in background.
    /// </summary>
    /// <remarks>
    /// Con <paramref name="servizi"/> sposta avanti l'orologio a ogni tentativo:
    /// da .NET 10 tutto ExecuteAsync gira in background, quindi il timer del worker
    /// potrebbe non esistere ancora al primo spostamento.
    /// </remarks>
    private static async Task AspettaAsync(Func<Task<bool>> condizione, JobsTestServices? servizi = null)
    {
        var limite = DateTime.UtcNow.AddSeconds(10);

        while (!await condizione())
        {
            Assert.True(DateTime.UtcNow < limite, "Il worker non ha fatto in tempo.");

            servizi?.Time.Advance(Intervallo);
            await Task.Delay(20);
        }
    }

    /// <summary>
    /// Sposta avanti l'orologio più volte, per far scattare sicuramente il timer del worker.
    /// </summary>
    private static async Task AvanzaAsync(JobsTestServices servizi)
    {
        for (var i = 0; i < 10; i++)
        {
            servizi.Time.Advance(Intervallo);
            await Task.Delay(20);
        }
    }

    private static Task<int> EsecuzioniAsync(JobsTestServices servizi, bool? riuscite) =>
        servizi.DbAsync(db => db.BackgroundJobExecutions.CountAsync(e => e.Success == riuscite));

    private static RicorrenzeWorker Ricorrenze(JobsTestServices s) => new(
        s.Provider.GetRequiredService<IServiceScopeFactory>(),
        NullLogger<RicorrenzeWorker>.Instance,
        s.Time,
        s.Registry);

    private static LogCleanupWorker Pulizia(JobsTestServices s) => new(
        s.Provider.GetRequiredService<IServiceScopeFactory>(),
        NullLogger<LogCleanupWorker>.Instance,
        s.Time,
        s.Registry);

    #region RicorrenzeWorker

    /// <summary>
    /// Verifica che il job delle ricorrenze parta subito all'avvio,
    /// registri le scadenze arretrate e riparta a ogni intervallo.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_EseguitoAllAvvioEAdOgniIntervallo()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra(RicorrenzeWorker.JobId, Intervallo);

        await servizi.DbAsync(async db =>
        {
            db.Ricorrenze.Add(new Ricorrenza
            {
                Descrizione = "Affitto",
                Tipo = LifeCore.Features.Movimenti.Enums.TipoMovimento.Uscita,
                Importo = 700m,
                CategoriaId = 1,
                Frequenza = LifeCore.Features.Ricorrenze.Enums.FrequenzaRicorrenza.Mensile,
                DataInizio = new DateOnly(2026, 9, 1),
                Automatica = true
            });
            return await db.SaveChangesAsync();
        });

        var worker = Ricorrenze(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, true) == 1);
        Assert.Equal(2, await servizi.DbAsync(db => db.Movimenti.CountAsync()));

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, true) >= 2, servizi);

        await worker.StopAsync(CancellationToken.None);

        var stato = servizi.Registry.GetAll().Single();
        Assert.True(stato.LastSuccess);
        Assert.False(stato.IsRunning);
    }

    /// <summary>
    /// Verifica che un job disabilitato non venga eseguito.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_Disabilitato_NonEsegue()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra(RicorrenzeWorker.JobId, Intervallo, abilitato: false);

        var worker = Ricorrenze(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AvanzaAsync(servizi);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, await servizi.DbAsync(db => db.BackgroundJobExecutions.CountAsync()));
    }

    /// <summary>
    /// Verifica che un errore venga salvato nello storico e nello stato,
    /// senza fermare il worker.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_Errore_RegistraFallimento()
    {
        await using JobsTestServices servizi = new(s =>
            s.AddScoped(sp => new RicorrenzeService(JobsTestServices.DbNonDisponibile(), sp.GetRequiredService<TimeProvider>())));
        servizi.Registra(RicorrenzeWorker.JobId, Intervallo);

        var worker = Ricorrenze(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, false) == 1);

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, false) >= 2, servizi);

        await worker.StopAsync(CancellationToken.None);

        var stato = servizi.Registry.GetAll().Single();
        Assert.False(stato.LastSuccess);
        Assert.NotNull(stato.LastError);
    }

    #endregion

    #region LogCleanupWorker

    /// <summary>
    /// Verifica che la pulizia parta solo allo scadere dell'intervallo
    /// e cancelli i log più vecchi di sette giorni.
    /// </summary>
    [Fact]
    public async Task Pulizia_EseguitaAlloScadereDellIntervallo()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra("log-cleanup", Intervallo);

        await servizi.DbAsync(async db =>
        {
            db.Logs.AddRange(
                new Log { Message = "vecchio", TimeStamp = new DateTime(2026, 10, 1) },
                new Log { Message = "recente", TimeStamp = new DateTime(2026, 10, 20) });
            return await db.SaveChangesAsync();
        });

        var worker = Pulizia(servizi);
        await worker.StartAsync(CancellationToken.None);

        await Task.Delay(100);
        Assert.Equal(0, await EsecuzioniAsync(servizi, true));

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, true) >= 1, servizi);

        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(["recente"], await servizi.DbAsync(db => db.Logs.Select(l => l.Message).ToListAsync()));
    }

    /// <summary>
    /// Verifica che la pulizia disabilitata non venga eseguita.
    /// </summary>
    [Fact]
    public async Task Pulizia_Disabilitata_NonEsegue()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra("log-cleanup", Intervallo, abilitato: false);

        var worker = Pulizia(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AvanzaAsync(servizi);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, await servizi.DbAsync(db => db.BackgroundJobExecutions.CountAsync()));
    }

    /// <summary>
    /// Verifica che un job già in esecuzione (per esempio avviato a mano) venga saltato.
    /// </summary>
    [Fact]
    public async Task Pulizia_GiaInEsecuzione_Salta()
    {
        await using JobsTestServices servizi = new();
        servizi.Registra("log-cleanup", Intervallo);
        servizi.Registry.TryStart("log-cleanup");

        var worker = Pulizia(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AvanzaAsync(servizi);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, await servizi.DbAsync(db => db.BackgroundJobExecutions.CountAsync()));
    }

    /// <summary>
    /// Verifica che un errore della pulizia venga salvato nello storico e nello stato.
    /// </summary>
    [Fact]
    public async Task Pulizia_Errore_RegistraFallimento()
    {
        await using JobsTestServices servizi = new(s =>
            s.AddScoped(sp => new LogCleanupService(
                JobsTestServices.DbNonDisponibile(),
                sp.GetRequiredService<ILogger<LogCleanupService>>(),
                sp.GetRequiredService<TimeProvider>())));
        servizi.Registra("log-cleanup", Intervallo);

        var worker = Pulizia(servizi);
        await worker.StartAsync(CancellationToken.None);

        await AspettaAsync(async () => await EsecuzioniAsync(servizi, false) >= 1, servizi);

        await worker.StopAsync(CancellationToken.None);

        Assert.False(servizi.Registry.GetAll().Single().LastSuccess);
    }

    #endregion
}
