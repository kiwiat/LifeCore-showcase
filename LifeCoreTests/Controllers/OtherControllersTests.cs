using LifeCore.BackgroundJobs.DTOs;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.BackgroundJobs.Queries;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Controllers;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.AttivitaRecenti.DTOs;
using LifeCore.Features.AttivitaRecenti.Queries;
using LifeCore.Features.Candidature.Commands;
using LifeCore.Features.Candidature.Queries;
using LifeCore.Features.Categorie.Commands;
using LifeCore.Features.Categorie.Queries;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Ricorrenze.Commands;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Ricorrenze.Queries;
using LifeCore.Features.Statistiche.Queries;
using LifeCoreTests.Features.Movimenti;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Moq;

namespace LifeCoreTests.Controllers;

/// <summary>
/// Test dei controller che inoltrano le richieste a MediatR
/// e traducono gli esiti in codici HTTP.
/// </summary>
public class OtherControllersTests
{
    private readonly Mock<ISender> sender = new();

    private void Restituisce<TRisposta>(TRisposta risposta) =>
        sender.Setup(s => s.Send(It.IsAny<IRequest<TRisposta>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(risposta);

    #region Candidature

    private static readonly CreateCandidaturaCommand NuovaCandidatura =
        new(new DateOnly(2026, 10, 20), "Contoso", "Dev", "LinkedIn", StatoCandidatura.Inviata, null, null);

    private static UpdateCandidaturaCommand ModificaCandidatura(int id) =>
        new(id, new DateOnly(2026, 10, 20), "Contoso", "Dev", "LinkedIn", StatoCandidatura.Colloquio, null, null);

    /// <summary>
    /// Verifica elenco e creazione delle candidature.
    /// </summary>
    [Fact]
    public async Task Candidature_GetAllECreate()
    {
        CandidatureController controller = new(sender.Object);

        List<CandidaturaDto> elenco = [];
        Restituisce(elenco);
        Assert.Same(elenco, Assert.IsType<OkObjectResult>((await controller.GetAll(new GetCandidatureQuery(), default)).Result).Value);

        Restituisce(7);
        var creata = Assert.IsType<CreatedAtActionResult>((await controller.Create(NuovaCandidatura, default)).Result);
        Assert.Equal(7, creata.Value);
    }

    /// <summary>
    /// Verifica gli esiti della modifica: id diversi, non trovata, aggiornata.
    /// </summary>
    [Fact]
    public async Task Candidature_Update_RestituisceEsito()
    {
        CandidatureController controller = new(sender.Object);

        Assert.IsType<BadRequestResult>(await controller.Update(1, ModificaCandidatura(2), default));

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.Update(1, ModificaCandidatura(1), default));

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.Update(1, ModificaCandidatura(1), default));
    }

    /// <summary>
    /// Verifica gli esiti dell'eliminazione.
    /// </summary>
    [Fact]
    public async Task Candidature_Delete_RestituisceEsito()
    {
        CandidatureController controller = new(sender.Object);

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.Delete(1, default));

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.Delete(1, default));
    }

    /// <summary>
    /// Verifica scheda e diario: scheda non trovata o trovata, voce con id diversi, su candidatura
    /// inesistente o aggiunta, ed eliminazione di una voce.
    /// </summary>
    [Fact]
    public async Task Candidature_SchedaEDiario_RestituisconoEsito()
    {
        CandidatureController controller = new(sender.Object);

        Restituisce<CandidaturaDettaglioDto?>(null);
        Assert.IsType<NotFoundResult>((await controller.Get(1, default)).Result);

        CandidaturaDettaglioDto scheda = new(
            new CandidaturaDto(1, new DateOnly(2026, 10, 20), "Contoso", "Dev", "LinkedIn", StatoCandidatura.Inviata, null, null),
            null,
            []);
        Restituisce<CandidaturaDettaglioDto?>(scheda);
        Assert.Same(scheda, Assert.IsType<OkObjectResult>((await controller.Get(1, default)).Result).Value);

        AggiungiEventoCandidaturaCommand voce = new(1, new DateTime(2026, 12, 7, 10, 0, 0), TipoEventoCandidatura.Telefonata, "Laura", "RAL 40k");

        Assert.IsType<BadRequestResult>((await controller.AggiungiEvento(2, voce, default)).Result);

        Restituisce<int?>(null);
        Assert.IsType<NotFoundResult>((await controller.AggiungiEvento(1, voce, default)).Result);

        Restituisce<int?>(5);
        Assert.Equal(5, Assert.IsType<CreatedAtActionResult>((await controller.AggiungiEvento(1, voce, default)).Result).Value);

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.EliminaEvento(5, default));

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.EliminaEvento(5, default));
    }

    /// <summary>
    /// Verifica gli endpoint delle cose da chiarire e delle regole.
    /// </summary>
    [Fact]
    public async Task Candidature_DomandeERegole_RestituisconoEsito()
    {
        CandidatureController controller = new(sender.Object);

        AggiungiDomandaCandidaturaCommand domanda = new(1, "Contratto indeterminato?");

        Assert.IsType<BadRequestResult>((await controller.AggiungiDomanda(2, domanda, default)).Result);

        Restituisce<int?>(null);
        Assert.IsType<NotFoundResult>((await controller.AggiungiDomanda(1, domanda, default)).Result);

        Restituisce<int?>(3);
        Assert.Equal(3, Assert.IsType<CreatedAtActionResult>((await controller.AggiungiDomanda(1, domanda, default)).Result).Value);

        AggiornaDomandaCandidaturaCommand chiarita = new(3, true, "Sì");

        Assert.IsType<BadRequestResult>(await controller.AggiornaDomanda(4, chiarita, default));

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.AggiornaDomanda(3, chiarita, default));
        Assert.IsType<NotFoundResult>(await controller.EliminaDomanda(3, default));

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.AggiornaDomanda(3, chiarita, default));
        Assert.IsType<NoContentResult>(await controller.EliminaDomanda(3, default));

        Restituisce("Chiedere sempre il cliente.");
        Assert.Equal(
            new RegoleCandidatureDto("Chiedere sempre il cliente."),
            Assert.IsType<OkObjectResult>((await controller.GetRegole(default)).Result).Value);

        Assert.IsType<NoContentResult>(await controller.SalvaRegole(new SalvaRegoleCandidatureCommand("RAL coerente."), default));
        sender.Verify(s => s.Send(It.Is<SalvaRegoleCandidatureCommand>(c => c.Testo == "RAL coerente."), It.IsAny<CancellationToken>()));
    }

    #endregion

    #region Movimenti e categorie

    private static readonly CreaMovimentoCommand NuovoMovimento =
        new(TipoMovimento.Uscita, new DateOnly(2026, 10, 20), 21m, "Claude", 6, null);

    private static readonly ModificaMovimentoCommand ModificaMovimento =
        new(0, TipoMovimento.Uscita, new DateOnly(2026, 10, 20), 21m, "Claude", 6, null);

    /// <summary>
    /// Verifica elenco, saldo, saldo iniziale e creazione dei movimenti.
    /// </summary>
    [Fact]
    public async Task Movimenti_LetturaECreazione()
    {
        MovimentiController controller = new(sender.Object);

        MovimentiPaginatiDto pagina = new([], 0, 0, 0, 0);
        Restituisce(pagina);
        Assert.Same(pagina, Assert.IsType<OkObjectResult>((await controller.GetAll(new GetMovimentiQuery(), default)).Result).Value);

        SaldoDto saldo = new([], 0);
        Restituisce(saldo);
        Assert.Same(saldo, Assert.IsType<OkObjectResult>((await controller.GetSaldo(default)).Result).Value);

        Assert.IsType<NoContentResult>(await controller.ImpostaSaldoIniziale(new ImpostaSaldoInizialeCommand(100m), default));
        sender.Verify(s => s.Send(new ImpostaSaldoInizialeCommand(100m), It.IsAny<CancellationToken>()), Times.Once);

        Restituisce(5);
        Assert.IsType<CreatedAtActionResult>(await controller.Crea(NuovoMovimento, default));
    }

    /// <summary>
    /// Verifica che la modifica usi l'id della route e gli esiti di modifica ed eliminazione.
    /// </summary>
    [Fact]
    public async Task Movimenti_ModificaEdEliminazione()
    {
        MovimentiController controller = new(sender.Object);

        var attesa = ModificaMovimento with { Id = 9 };

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.Modifica(9, ModificaMovimento, default));
        sender.Verify(s => s.Send(attesa, It.IsAny<CancellationToken>()), Times.Once);
        Assert.IsType<NoContentResult>(await controller.Elimina(9, default));

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.Modifica(9, ModificaMovimento, default));
        Assert.IsType<NotFoundResult>(await controller.Elimina(9, default));
    }

    /// <summary>
    /// Verifica elenco e creazione delle categorie.
    /// </summary>
    [Fact]
    public async Task Categorie_GetAllECrea()
    {
        CategorieController controller = new(sender.Object);

        List<CategoriaDto> categorie = [];
        Restituisce(categorie);
        Assert.Same(categorie, Assert.IsType<OkObjectResult>((await controller.GetAll(new GetCategorieQuery(), default)).Result).Value);

        Restituisce(15);
        Assert.IsType<CreatedAtActionResult>(await controller.Crea(new CreaCategoriaCommand("Palestra", TipoMovimento.Uscita), default));
    }

    #endregion

    #region Ricorrenze e statistiche

    private static readonly CreaRicorrenzaCommand NuovaRicorrenza = new(
        "Affitto", TipoMovimento.Uscita, 700m, 1, null, FrequenzaRicorrenza.Mensile, new DateOnly(2026, 11, 1), null, null, true);

    private static readonly ModificaRicorrenzaCommand ModificaRicorrenza =
        new(0, "Affitto", 750m, 1, null, null, null, true);

    /// <summary>
    /// Verifica elenco, creazione, proposte e statistiche.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_LetturaECreazione()
    {
        RicorrenzeController controller = new(sender.Object);

        List<RicorrenzaDto> ricorrenze = [];
        Restituisce(ricorrenze);
        Assert.Same(ricorrenze, Assert.IsType<OkObjectResult>((await controller.GetAll(default)).Result).Value);

        List<MovimentoDaConfermareDto> proposte = [];
        Restituisce(proposte);
        Assert.Same(proposte, Assert.IsType<OkObjectResult>((await controller.GetDaConfermare(default)).Result).Value);

        Restituisce(3);
        Assert.IsType<CreatedAtActionResult>(await controller.Crea(NuovaRicorrenza, default));

        StatisticheDto statistiche = new(2026, 10, null!, null!, null!, null, [], [], [], null!, null!);
        Restituisce(statistiche);
        var stat = await new StatisticheController(sender.Object).Get(new GetStatisticheQuery(), default);
        Assert.Same(statistiche, Assert.IsType<OkObjectResult>(stat.Result).Value);

        QuadroSpeseDto quadro = new(null, new DateOnly(2026, 12, 15), 0, 0, [], []);
        Restituisce(quadro);
        var spese = await new StatisticheController(sender.Object).GetQuadroSpese(default);
        Assert.Same(quadro, Assert.IsType<OkObjectResult>(spese.Result).Value);
    }

    /// <summary>
    /// Verifica gli esiti di modifica, eliminazione, conferma e salto,
    /// e che gli id arrivino dalla route.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_OperazioniConEsito()
    {
        RicorrenzeController controller = new(sender.Object);
        ConfermaMovimentoCommand conferma = new(0, 52m, null);
        var modificaAttesa = ModificaRicorrenza with { Id = 4 };
        var confermaAttesa = conferma with { Id = 8 };

        Restituisce(true);
        Assert.IsType<NoContentResult>(await controller.Modifica(4, ModificaRicorrenza, default));
        Assert.IsType<NoContentResult>(await controller.Elimina(4, default));
        Assert.IsType<NoContentResult>(await controller.Conferma(8, conferma, default));
        Assert.IsType<NoContentResult>(await controller.Salta(8, default));

        sender.Verify(s => s.Send(modificaAttesa, It.IsAny<CancellationToken>()), Times.Once);
        sender.Verify(s => s.Send(confermaAttesa, It.IsAny<CancellationToken>()), Times.Once);

        Restituisce(false);
        Assert.IsType<NotFoundResult>(await controller.Modifica(4, ModificaRicorrenza, default));
        Assert.IsType<NotFoundResult>(await controller.Elimina(4, default));
        Assert.IsType<NotFoundResult>(await controller.Conferma(8, conferma, default));
        Assert.IsType<NotFoundResult>(await controller.Salta(8, default));
    }

    #endregion

    #region Attività e salute

    /// <summary>
    /// Verifica che le attività recenti vengano chieste con il limite indicato.
    /// </summary>
    [Fact]
    public async Task Activity_GetRecent_UsaIlLimite()
    {
        List<RecentActivityDto> attivita = [];
        Restituisce(attivita);

        var result = await new ActivityController(sender.Object).GetRecent(5, default);

        Assert.Same(attivita, Assert.IsType<OkObjectResult>(result.Result).Value);
        sender.Verify(s => s.Send(new GetRecentActivitiesQuery(5), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifica che /api/health risponda 200 se tutto è sano e 503 altrimenti.
    /// </summary>
    [Theory]
    [InlineData(HealthStatus.Healthy, StatusCodes.Status200OK)]
    [InlineData(HealthStatus.Degraded, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(HealthStatus.Unhealthy, StatusCodes.Status503ServiceUnavailable)]
    public async Task Health_CodiceInBaseAlloStato(HealthStatus stato, int codice)
    {
        HealthReport report = new(
            new Dictionary<string, HealthReportEntry>
            {
                ["database"] = new(stato, "descrizione", TimeSpan.FromMilliseconds(1), null, null)
            },
            TimeSpan.FromMilliseconds(1));

        Mock<HealthCheckService> health = new();
        health.Setup(h => h.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);

        var result = Assert.IsAssignableFrom<ObjectResult>(await new HealthController(health.Object).GetHealth(default));

        Assert.Equal(codice, result.StatusCode ?? StatusCodes.Status200OK);
    }

    #endregion

    #region Background jobs

    private static async Task<(BackgroundJobsController Controller, BackgroundJobRegistry Registry, AppDbContext Db)> JobsAsync(
        Mock<ISender> sender,
        IBackgroundJobRunner runner)
    {
        AppDbContext db = MovimentiTestDb.Crea();

        db.BackgroundJobs.Add(new BackgroundJob
        {
            Id = "log-cleanup",
            Name = "Log Cleanup",
            Description = "Pulizia",
            Interval = TimeSpan.FromMinutes(1)
        });
        await db.SaveChangesAsync();

        BackgroundJobRegistry registry = new();
        registry.Register("log-cleanup", "Log Cleanup", "Pulizia", TimeSpan.FromMinutes(1));

        return (new BackgroundJobsController(registry, sender.Object, runner, new BackgroundJobConfigurationService(db)), registry, db);
    }

    /// <summary>
    /// Verifica che start e stop aggiornino sia il database sia lo stato in memoria.
    /// </summary>
    [Fact]
    public async Task BackgroundJobs_StartEStop()
    {
        var (controller, registry, db) = await JobsAsync(sender, Mock.Of<IBackgroundJobRunner>());
        await using var _ = db;

        Assert.IsType<NoContentResult>(await controller.Start("log-cleanup", default));
        Assert.True(registry.GetAll().Single().IsEnabled);
        Assert.True((await db.BackgroundJobs.FindAsync("log-cleanup"))!.IsEnabled);

        Assert.IsType<NoContentResult>(await controller.Stop("log-cleanup", default));
        Assert.False(registry.GetAll().Single().IsEnabled);
        Assert.False((await db.BackgroundJobs.FindAsync("log-cleanup"))!.IsEnabled);

        Assert.Single(Assert.IsAssignableFrom<IEnumerable<object>>(
            Assert.IsType<OkObjectResult>(controller.GetAll().Result).Value));
    }

    /// <summary>
    /// Verifica l'esecuzione manuale: 204 se parte, 409 se è già in corso.
    /// </summary>
    [Fact]
    public async Task BackgroundJobs_Run_RestituisceEsito()
    {
        Mock<IBackgroundJobRunner> runner = new();
        var (controller, _, db) = await JobsAsync(sender, runner.Object);
        await using var _db = db;

        Assert.IsType<NoContentResult>(await controller.Run("log-cleanup", default));

        runner.Setup(r => r.RunAsync("log-cleanup", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("già in esecuzione"));

        var conflitto = Assert.IsType<ConflictObjectResult>(await controller.Run("log-cleanup", default));
        Assert.Equal("già in esecuzione", conflitto.Value);
    }

    /// <summary>
    /// Verifica storico e metriche, compreso il 404 per un job senza esecuzioni.
    /// </summary>
    [Fact]
    public async Task BackgroundJobs_EsecuzioniEMetriche()
    {
        var (controller, _, db) = await JobsAsync(sender, Mock.Of<IBackgroundJobRunner>());
        await using var _db = db;

        List<BackgroundJobExecutionDto> esecuzioni = [];
        Restituisce(esecuzioni);
        Assert.Same(esecuzioni, Assert.IsType<OkObjectResult>((await controller.GetExecutions("log-cleanup", 10, default)).Result).Value);
        sender.Verify(s => s.Send(new GetBackgroundJobExecutionsQuery("log-cleanup", 10), It.IsAny<CancellationToken>()), Times.Once);

        Restituisce<BackgroundJobMetricsDto?>(null);
        Assert.IsType<NotFoundResult>((await controller.GetMetrics("log-cleanup", default)).Result);

        BackgroundJobMetricsDto metriche = new("log-cleanup", 1, 1, 0, 100, 5, 5, 5, DateTimeOffset.UtcNow);
        Restituisce<BackgroundJobMetricsDto?>(metriche);
        Assert.Same(metriche, Assert.IsType<OkObjectResult>((await controller.GetMetrics("log-cleanup", default)).Result).Value);
    }

    #endregion
}
