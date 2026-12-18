using LifeCore.Controllers;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Commands;
using LifeCore.Features.Auto.Enums;
using LifeCore.Features.Auto.Queries;
using LifeCoreTests.Features.Movimenti;
using LifeCoreTests.Features.Ricorrenze;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace LifeCoreTests.Controllers;

/// <summary>
/// Test del controller dei veicoli con MediatR e handler veri su un database in memoria:
/// verificano insieme l'instradamento dell'id dalla rotta, l'handler e i dati salvati.
/// </summary>
public sealed class VeicoliControllerTests : IDisposable
{
    private readonly AppDbContext db = MovimentiTestDb.Crea();
    private readonly ServiceProvider services;
    private readonly VeicoliController controller;

    public VeicoliControllerTests()
    {
        ServiceCollection collection = new();
        collection.AddSingleton(db);
        collection.AddSingleton<TimeProvider>(RicorrenzeServiceTests.Oggi(2026, 11, 3));
        collection.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(VeicoliController).Assembly));

        services = collection.BuildServiceProvider();
        controller = new VeicoliController(services.GetRequiredService<ISender>());
    }

    public void Dispose()
    {
        services.Dispose();
        db.Dispose();
    }

    private static SalvaVeicoloCommand Veicolo(string nome = "Panda") =>
        new(null, nome, "Fiat", "Panda", "ab123cd", 2018, "Benzina", new DateOnly(2018, 3, 10), 30_000, 12, null);

    private static int Id(IActionResult risultato)
    {
        var ok = Assert.IsType<OkObjectResult>(risultato);
        return (int)ok.Value!.GetType().GetProperty("id")!.GetValue(ok.Value)!;
    }

    private async Task<int> CreaVeicolo(string nome = "Panda") =>
        Id(await controller.Crea(Veicolo(nome) with { Id = 99 }, CancellationToken.None));

    #region Veicolo

    /// <summary>
    /// Crea ignora l'id del corpo; Modifica usa quello della rotta; GetAll mette prima gli attivi.
    /// </summary>
    [Fact]
    public async Task CreaModificaEGetAll()
    {
        int panda = await CreaVeicolo();
        int fiesta = await CreaVeicolo("Fiesta");
        Assert.NotEqual(99, panda);

        var modifica = await controller.Modifica(panda, Veicolo("Panda vecchia") with { Attivo = false }, CancellationToken.None);
        Assert.IsType<NoContentResult>(modifica);

        var tutti = Assert.IsType<OkObjectResult>((await controller.GetAll(CancellationToken.None)).Result);
        var lista = Assert.IsType<List<VeicoloDto>>(tutti.Value);
        Assert.Equal([fiesta, panda], lista.Select(v => v.Id));
        Assert.Equal(("Panda vecchia", false, "AB123CD"), (lista[1].Nome, lista[1].Attivo, lista[1].Targa));
    }

    /// <summary>
    /// Modifica ed Elimina di un veicolo inesistente rispondono 404.
    /// </summary>
    [Fact]
    public async Task VeicoloInesistente_NotFound()
    {
        Assert.IsType<NotFoundResult>(await controller.Modifica(404, Veicolo(), CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Elimina(404, CancellationToken.None));
        Assert.IsType<NotFoundResult>((await controller.GetDashboard(404, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await controller.GetStatistiche(404, CancellationToken.None)).Result);
    }

    /// <summary>
    /// Eliminare un veicolo toglie anche lo storico, compresi gli esiti dei controlli
    /// (che puntano alle voci e vanno rimossi prima), senza toccare gli altri veicoli.
    /// </summary>
    [Fact]
    public async Task Elimina_TogliePureLoStorico()
    {
        int panda = await CreaVeicolo();
        int altra = await CreaVeicolo("Altra");

        foreach (int id in new[] { panda, altra })
        {
            var voce = db.VociControllo.First(v => v.VeicoloId == id);
            await controller.RegistraControllo(id,
                new RegistraControlloCommand(0, new DateOnly(2026, 10, 1), 40_000, null, [new EsitoVoceDto(voce.Id, EsitoControllo.Ok, null)]),
                CancellationToken.None);
        }

        Assert.IsType<NoContentResult>(await controller.Elimina(panda, CancellationToken.None));

        Assert.Null(await db.Veicoli.FindAsync(panda));
        Assert.All(db.EsitiControllo.ToList(), e => Assert.Equal(altra, db.VociControllo.Single(v => v.Id == e.VoceId).VeicoloId));
        Assert.Single(db.EsitiControllo);
    }

    #endregion

    #region Km, interventi, voci, controlli e oggetti

    /// <summary>
    /// Letture km: l'id del veicolo arriva dalla rotta; eliminare una lettura inesistente risponde 404.
    /// </summary>
    [Fact]
    public async Task LettureKm_AggiuntaEdEliminazione()
    {
        int panda = await CreaVeicolo();

        int lettura = Id(await controller.AggiungiKm(panda, new AggiungiLetturaKmCommand(0, new DateOnly(2026, 11, 1), 50_000), CancellationToken.None));
        Assert.Equal(panda, (await db.LettureKm.FindAsync(lettura))!.VeicoloId);

        Assert.IsType<NoContentResult>(await controller.EliminaKm(lettura, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.EliminaKm(lettura, CancellationToken.None));
    }

    /// <summary>
    /// Un intervento si modifica solo attraverso il suo veicolo: con un altro veicolo nella rotta risponde 404.
    /// </summary>
    [Fact]
    public async Task Interventi_CreaModificaElimina()
    {
        int panda = await CreaVeicolo();
        int altra = await CreaVeicolo("Altra");
        SalvaInterventoCommand bollo = new(5, 0, TipoIntervento.Bollo, new DateOnly(2026, 1, 10), null, " ACI ", 180m, null, null, new DateOnly(2026, 12, 31), null);

        int intervento = Id(await controller.CreaIntervento(panda, bollo, CancellationToken.None));
        var salvato = (await db.InterventiVeicolo.FindAsync(intervento))!;
        Assert.Equal((panda, "ACI"), (salvato.VeicoloId, salvato.Luogo));

        Assert.IsType<NoContentResult>(await controller.ModificaIntervento(panda, intervento, bollo with { Costo = 200m }, CancellationToken.None));
        Assert.Equal(200m, (await db.InterventiVeicolo.FindAsync(intervento))!.Costo);

        Assert.IsType<NotFoundResult>(await controller.ModificaIntervento(altra, intervento, bollo, CancellationToken.None));

        Assert.IsType<NoContentResult>(await controller.EliminaIntervento(intervento, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.EliminaIntervento(intervento, CancellationToken.None));
    }

    /// <summary>
    /// Una voce nuova va in fondo alla checklist; eliminarla toglie anche i suoi esiti passati.
    /// </summary>
    [Fact]
    public async Task VociControllo_InFondoEdEliminateConGliEsiti()
    {
        int panda = await CreaVeicolo();
        int altra = await CreaVeicolo("Altra");

        int voce = Id(await controller.CreaVoce(panda, new SalvaVoceControlloCommand(1, 0, " Spazzole "), CancellationToken.None));
        var salvata = (await db.VociControllo.FindAsync(voce))!;
        Assert.Equal(("Spazzole", SalvaVeicoloHandler.VociPredefinite.Length), (salvata.Nome, salvata.Ordine));

        Assert.IsType<NoContentResult>(await controller.ModificaVoce(panda, voce, new SalvaVoceControlloCommand(null, 0, "Spazzole tergicristallo"), CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.ModificaVoce(altra, voce, new SalvaVoceControlloCommand(null, 0, "X"), CancellationToken.None));

        await controller.RegistraControllo(panda,
            new RegistraControlloCommand(0, new DateOnly(2026, 10, 1), null, null, [new EsitoVoceDto(voce, EsitoControllo.DaTenereDOcchio, " usurate ")]),
            CancellationToken.None);
        Assert.Equal("usurate", db.EsitiControllo.Single().Nota);

        Assert.IsType<NoContentResult>(await controller.EliminaVoce(voce, CancellationToken.None));
        Assert.Empty(db.EsitiControllo);
        Assert.IsType<NotFoundResult>(await controller.EliminaVoce(voce, CancellationToken.None));
    }

    /// <summary>
    /// La prima voce di un veicolo senza checklist ha ordine zero.
    /// </summary>
    [Fact]
    public async Task VociControllo_PrimaVoceHaOrdineZero()
    {
        int panda = await CreaVeicolo();
        db.VociControllo.RemoveRange(db.VociControllo.Where(v => v.VeicoloId == panda));
        await db.SaveChangesAsync();

        int voce = Id(await controller.CreaVoce(panda, new SalvaVoceControlloCommand(null, 0, "Unica"), CancellationToken.None));

        Assert.Equal(0, (await db.VociControllo.FindAsync(voce))!.Ordine);
    }

    /// <summary>
    /// La dashboard conta gli esiti di ogni controllo; un controllo eliminato sparisce.
    /// </summary>
    [Fact]
    public async Task Controlli_ContatiNellaDashboardEdEliminati()
    {
        int panda = await CreaVeicolo();
        var voci = db.VociControllo.Where(v => v.VeicoloId == panda).OrderBy(v => v.Ordine).Take(3).ToList();

        int controllo = Id(await controller.RegistraControllo(panda, new RegistraControlloCommand(0, new DateOnly(2026, 10, 1), 41_000, "giro", [
            new EsitoVoceDto(voci[0].Id, EsitoControllo.Ok, null),
            new EsitoVoceDto(voci[1].Id, EsitoControllo.DaTenereDOcchio, null),
            new EsitoVoceDto(voci[2].Id, EsitoControllo.DaSistemare, null)
        ]), CancellationToken.None));

        var dashboard = Assert.IsType<DashboardVeicoloDto>(
            Assert.IsType<OkObjectResult>((await controller.GetDashboard(panda, CancellationToken.None)).Result).Value);
        Assert.Equal(new ControlloDto(controllo, new DateOnly(2026, 10, 1), 41_000, "giro", 1, 1, 1), dashboard.Controlli.Single());
        Assert.Equal((41_000, new DateOnly(2026, 10, 1)), (dashboard.KmAttuali, dashboard.DataKm));
        Assert.Null(dashboard.StatoControlli.Last().UltimoEsito);

        Assert.IsType<NoContentResult>(await controller.EliminaControllo(controllo, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.EliminaControllo(controllo, CancellationToken.None));
    }

    /// <summary>
    /// Oggetti a bordo: creazione, modifica attraverso il proprio veicolo, eliminazione.
    /// </summary>
    [Fact]
    public async Task Oggetti_CreaModificaElimina()
    {
        int panda = await CreaVeicolo();
        int altra = await CreaVeicolo("Altra");

        int oggetto = Id(await controller.CreaOggetto(panda, new SalvaOggettoCommand(3, 0, " Estintore ", true, new DateOnly(2028, 1, 1), null), CancellationToken.None));
        Assert.Equal(("Estintore", panda), ((await db.OggettiABordo.FindAsync(oggetto))!.Nome, (await db.OggettiABordo.FindAsync(oggetto))!.VeicoloId));

        Assert.IsType<NoContentResult>(await controller.ModificaOggetto(panda, oggetto, new SalvaOggettoCommand(null, 0, "Estintore", false, null, "da comprare"), CancellationToken.None));
        Assert.False((await db.OggettiABordo.FindAsync(oggetto))!.Presente);
        Assert.IsType<NotFoundResult>(await controller.ModificaOggetto(altra, oggetto, new SalvaOggettoCommand(null, 0, "X", true, null, null), CancellationToken.None));

        Assert.IsType<NoContentResult>(await controller.EliminaOggetto(oggetto, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.EliminaOggetto(oggetto, CancellationToken.None));
    }

    /// <summary>
    /// Stato degli oggetti: senza scadenza è sconosciuto, scaduto se passato, in arrivo entro il preavviso, altrimenti ok.
    /// </summary>
    [Fact]
    public async Task Oggetti_StatoDellaScadenza()
    {
        int panda = await CreaVeicolo();
        db.OggettiABordo.RemoveRange(db.OggettiABordo.Where(o => o.VeicoloId == panda));
        db.OggettiABordo.AddRange(
            new OggettoABordo { VeicoloId = panda, Nome = "A senza" },
            new OggettoABordo { VeicoloId = panda, Nome = "B scaduto", Scadenza = new DateOnly(2026, 11, 2) },
            new OggettoABordo { VeicoloId = panda, Nome = "C in arrivo", Scadenza = new DateOnly(2026, 11, 3) },
            new OggettoABordo { VeicoloId = panda, Nome = "D ok", Scadenza = new DateOnly(2027, 11, 3) });
        await db.SaveChangesAsync();

        var dashboard = Assert.IsType<DashboardVeicoloDto>(
            Assert.IsType<OkObjectResult>((await controller.GetDashboard(panda, CancellationToken.None)).Result).Value);

        Assert.Equal(
            [StatoScadenza.Sconosciuta, StatoScadenza.Scaduta, StatoScadenza.InArrivo, StatoScadenza.Ok],
            dashboard.Oggetti.Select(o => o.StatoScadenza));
        Assert.Null(dashboard.KmAttuali);
        Assert.Null(dashboard.KmAnno);
    }

    /// <summary>
    /// Le statistiche del veicolo passano dal controller.
    /// </summary>
    [Fact]
    public async Task Statistiche_Ok()
    {
        int panda = await CreaVeicolo();

        var risultato = Assert.IsType<OkObjectResult>((await controller.GetStatistiche(panda, CancellationToken.None)).Result);

        Assert.IsType<StatisticheVeicoloDto>(risultato.Value);
    }

    #endregion

    #region Calcoli e validatori

    /// <summary>
    /// Km all'anno: servono almeno due letture distanti 30 giorni.
    /// </summary>
    [Fact]
    public void KmAnno_ServonoAlmeno30Giorni()
    {
        LetturaKm Lettura(int giorno, int km) => new() { Data = new DateOnly(2026, 1, 1).AddDays(giorno), Km = km };

        Assert.Null(GetDashboardVeicoloHandler.KmAnno([Lettura(0, 1_000)]));
        Assert.Null(GetDashboardVeicoloHandler.KmAnno([Lettura(0, 1_000), Lettura(29, 2_000)]));
        Assert.Equal(12_167, GetDashboardVeicoloHandler.KmAnno([Lettura(0, 1_000), Lettura(30, 2_000)]));
    }

    /// <summary>
    /// Valori limite dei validatori di letture, voci e oggetti, e veicolo inesistente.
    /// </summary>
    [Fact]
    public async Task Validatori_ValoriLimite()
    {
        int panda = await CreaVeicolo();
        DateOnly oggi = new(2026, 11, 3);

        AggiungiLetturaKmValidator letture = new(db);
        Assert.True((await letture.ValidateAsync(new AggiungiLetturaKmCommand(panda, oggi, 0))).IsValid);
        Assert.True((await letture.ValidateAsync(new AggiungiLetturaKmCommand(panda, oggi, 5_000_000))).IsValid);
        Assert.Equal(3, (await letture.ValidateAsync(new AggiungiLetturaKmCommand(404, default, -1))).Errors.Count);
        Assert.False((await letture.ValidateAsync(new AggiungiLetturaKmCommand(panda, oggi, 5_000_001))).IsValid);

        SalvaVoceControlloValidator voci = new(db);
        Assert.True((await voci.ValidateAsync(new SalvaVoceControlloCommand(null, panda, new string('a', 100)))).IsValid);
        Assert.False((await voci.ValidateAsync(new SalvaVoceControlloCommand(null, panda, new string('a', 101)))).IsValid);
        Assert.Equal(2, (await voci.ValidateAsync(new SalvaVoceControlloCommand(null, 404, "  "))).Errors.Count);

        SalvaOggettoValidator oggetti = new(db);
        Assert.True((await oggetti.ValidateAsync(new SalvaOggettoCommand(null, panda, "Triangolo", true, null, new string('a', 500)))).IsValid);
        Assert.Equal(3, (await oggetti.ValidateAsync(new SalvaOggettoCommand(null, 404, "", true, null, new string('a', 501)))).Errors.Count);

        SalvaInterventoValidator interventi = new(db);
        var errato = await interventi.ValidateAsync(new SalvaInterventoCommand(null, 404, (TipoIntervento)99, default, -1, null, 1.001m, null, null, null, null));
        Assert.Equal(5, errato.Errors.Count);

        var veicolo = new SalvaVeicoloValidator();
        Assert.True((await veicolo.ValidateAsync(Veicolo())).IsValid);
        Assert.Equal(4, (await veicolo.ValidateAsync(Veicolo(" ") with { Anno = 1899, TagliandoOgniKm = 0, TagliandoOgniMesi = 121 })).Errors.Count);
    }

    /// <summary>
    /// Un controllo con la stessa voce due volte, o con un esito non valido, è rifiutato.
    /// </summary>
    [Fact]
    public async Task Controllo_VoceRipetutaOEsitoNonValido()
    {
        int panda = await CreaVeicolo();
        int voce = db.VociControllo.First(v => v.VeicoloId == panda).Id;
        RegistraControlloValidator validator = new(db);

        Assert.False((await validator.ValidateAsync(new RegistraControlloCommand(panda, new DateOnly(2026, 11, 3), null, null,
            [new EsitoVoceDto(voce, EsitoControllo.Ok, null), new EsitoVoceDto(voce, EsitoControllo.DaSistemare, null)]))).IsValid);

        Assert.False((await validator.ValidateAsync(new RegistraControlloCommand(panda, new DateOnly(2026, 11, 3), null, null,
            [new EsitoVoceDto(voce, (EsitoControllo)0, null)]))).IsValid);
    }

    #endregion
}
