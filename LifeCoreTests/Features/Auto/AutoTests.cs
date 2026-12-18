using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Commands;
using LifeCore.Features.Auto.Enums;
using LifeCore.Features.Auto.Queries;
using LifeCore.Features.Auto.Services;
using LifeCore.Features.Movimenti.Enums;
using LifeCoreTests.Features.Movimenti;
using LifeCoreTests.Features.Ricorrenze;

namespace LifeCoreTests.Features.Auto;

public class AutoTests
{
    private static readonly DateOnly Oggi = new(2026, 11, 3);

    private static Veicolo Panda(DateOnly? immatricolazione = null) => new()
    {
        Id = 1,
        Nome = "Panda",
        DataImmatricolazione = immatricolazione,
        TagliandoOgniKm = 30_000,
        TagliandoOgniMesi = 12
    };

    private static InterventoVeicolo Intervento(TipoIntervento tipo, DateOnly data, int? km = null, DateOnly? validoFino = null) =>
        new() { Tipo = tipo, Data = data, Km = km, ValidoFino = validoFino, VeicoloId = 1 };

    private static ScadenzaDto Scadenza(List<ScadenzaDto> scadenze, TipoIntervento tipo) => scadenze.Single(s => s.Tipo == tipo);

    #region Scadenze

    /// <summary>
    /// Revisione: prima a 4 anni dall'immatricolazione, poi ogni 2 dall'ultima.
    /// </summary>
    [Fact]
    public void Revisione_PrimaA4AnniPoiOgni2()
    {
        var senza = CalcoloScadenze.Calcola(Panda(new DateOnly(2023, 3, 10)), [], null, Oggi);
        Assert.Equal(new DateOnly(2027, 3, 10), Scadenza(senza, TipoIntervento.Revisione).Data);

        var con = CalcoloScadenze.Calcola(Panda(new DateOnly(2018, 3, 10)), [Intervento(TipoIntervento.Revisione, new DateOnly(2024, 11, 20))], null, Oggi);
        var revisione = Scadenza(con, TipoIntervento.Revisione);
        Assert.Equal(new DateOnly(2026, 11, 20), revisione.Data);
        Assert.Equal(StatoScadenza.InArrivo, revisione.Stato);
        Assert.Equal(17, revisione.GiorniMancanti);

        Assert.Equal(StatoScadenza.Sconosciuta, Scadenza(CalcoloScadenze.Calcola(Panda(), [], null, Oggi), TipoIntervento.Revisione).Stato);
    }

    /// <summary>
    /// Tagliando: scade per km o per mesi, quello che arriva prima.
    /// </summary>
    [Theory]
    [InlineData(50_000, StatoScadenza.Ok)]        // mancano 10.000 km e 4 mesi
    [InlineData(59_200, StatoScadenza.InArrivo)]  // mancano 800 km
    [InlineData(60_000, StatoScadenza.Scaduta)]   // km raggiunti
    public void Tagliando_PerKmOPerMesi(int kmAttuali, StatoScadenza atteso)
    {
        var tagliando = Scadenza(
            CalcoloScadenze.Calcola(Panda(), [Intervento(TipoIntervento.Tagliando, new DateOnly(2026, 3, 1), 30_000)], kmAttuali, Oggi),
            TipoIntervento.Tagliando);

        Assert.Equal(new DateOnly(2027, 3, 1), tagliando.Data);
        Assert.Equal(60_000, tagliando.Km);
        Assert.Equal(atteso, tagliando.Stato);
    }

    /// <summary>
    /// Tagliando scaduto per tempo anche se i km sono pochi.
    /// </summary>
    [Fact]
    public void Tagliando_ScadutoPerMesi()
    {
        var tagliando = Scadenza(
            CalcoloScadenze.Calcola(Panda(), [Intervento(TipoIntervento.Tagliando, new DateOnly(2025, 10, 1), 30_000)], 35_000, Oggi),
            TipoIntervento.Tagliando);

        Assert.Equal(StatoScadenza.Scaduta, tagliando.Stato);
    }

    /// <summary>
    /// Assicurazione e bollo: valgono fino alla data dell'ultimo pagamento.
    /// </summary>
    [Fact]
    public void AssicurazioneEBollo_PerValidita()
    {
        var scadenze = CalcoloScadenze.Calcola(Panda(),
        [
            Intervento(TipoIntervento.Assicurazione, new DateOnly(2026, 4, 1), validoFino: new DateOnly(2027, 4, 1)),
            Intervento(TipoIntervento.Bollo, new DateOnly(2025, 10, 1), validoFino: new DateOnly(2026, 10, 31))
        ], null, Oggi);

        Assert.Equal(StatoScadenza.Ok, Scadenza(scadenze, TipoIntervento.Assicurazione).Stato);
        Assert.Equal(StatoScadenza.Scaduta, Scadenza(scadenze, TipoIntervento.Bollo).Stato);
    }

    #endregion

    #region Comandi e dashboard

    /// <summary>
    /// Verifica che un veicolo nuovo riceva checklist e oggetti predefiniti
    /// e che la dashboard calcoli km attuali, km all'anno, stato dei controlli e oggetti in scadenza.
    /// </summary>
    [Fact]
    public async Task Dashboard_RiassumeIlVeicolo()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = (await new SalvaVeicoloHandler(db).Handle(
            new SalvaVeicoloCommand(null, " Panda ", "Fiat", "Panda", "ab123cd", 2018, "Benzina", new DateOnly(2018, 3, 10), 30_000, 12, null),
            CancellationToken.None))!.Value;

        var veicolo = await db.Veicoli.FindAsync(id);
        Assert.Equal(("Panda", "AB123CD"), (veicolo!.Nome, veicolo.Targa));
        Assert.Equal(SalvaVeicoloHandler.VociPredefinite.Length, db.VociControllo.Count());
        Assert.Equal(SalvaVeicoloHandler.OggettiPredefiniti.Length, db.OggettiABordo.Count());

        await new AggiungiLetturaKmHandler(db).Handle(new AggiungiLetturaKmCommand(id, new DateOnly(2025, 11, 3), 40_000), CancellationToken.None);
        await new AggiungiLetturaKmHandler(db).Handle(new AggiungiLetturaKmCommand(id, new DateOnly(2026, 11, 3), 52_000), CancellationToken.None);

        await new SalvaInterventoHandler(db).Handle(
            new SalvaInterventoCommand(null, id, TipoIntervento.Tagliando, new DateOnly(2026, 2, 1), 45_000, "Officina Rossi", 280m, "Olio e filtri", null, null, null),
            CancellationToken.None);

        var voce = db.VociControllo.OrderBy(v => v.Ordine).First();
        await new RegistraControlloHandler(db).Handle(
            new RegistraControlloCommand(id, new DateOnly(2026, 10, 1), null, null, [new EsitoVoceDto(voce.Id, EsitoControllo.Ok, null)]),
            CancellationToken.None);
        await new RegistraControlloHandler(db).Handle(
            new RegistraControlloCommand(id, new DateOnly(2026, 11, 1), null, null, [new EsitoVoceDto(voce.Id, EsitoControllo.DaSistemare, "bassa")]),
            CancellationToken.None);

        var kit = db.OggettiABordo.Single(o => o.Nome == "Kit di pronto soccorso");
        await new SalvaOggettoHandler(db).Handle(new SalvaOggettoCommand(kit.Id, id, kit.Nome, true, new DateOnly(2026, 11, 20), null), CancellationToken.None);

        db.Movimenti.Add(new Movimento
        {
            Tipo = TipoMovimento.Uscita, Data = new DateOnly(2026, 10, 5), Importo = 60m,
            Descrizione = "Benzina", CategoriaId = Categoria.IdAuto
        });
        await db.SaveChangesAsync();

        var dashboard = await new GetDashboardVeicoloHandler(db, RicorrenzeServiceTests.Oggi(2026, 11, 3))
            .Handle(new GetDashboardVeicoloQuery(id), CancellationToken.None);

        Assert.NotNull(dashboard);
        Assert.Equal(52_000, dashboard.KmAttuali);
        Assert.Equal(12_000, dashboard.KmAnno);
        Assert.Equal(75_000, Scadenza(dashboard.Scadenze, TipoIntervento.Tagliando).Km);

        var stato = dashboard.StatoControlli.Single(s => s.VoceId == voce.Id);
        Assert.Equal((EsitoControllo.DaSistemare, new DateOnly(2026, 11, 1), "bassa"), (stato.UltimoEsito!.Value, stato.DataUltimo!.Value, stato.Nota));

        Assert.Equal(StatoScadenza.InArrivo, dashboard.Oggetti.Single(o => o.Nome == "Kit di pronto soccorso").StatoScadenza);
        Assert.Equal((280m, 280m, 60m), (dashboard.CostiAnno, dashboard.CostiTotali, dashboard.SpeseAutoMovimentiAnno));
    }

    /// <summary>
    /// Verifica che un controllo con voci di un altro veicolo, o senza voci, sia rifiutato,
    /// e che un intervento con scadenza precedente alla data sia rifiutato.
    /// </summary>
    [Fact]
    public async Task Validatori_RifiutanoDatiIncoerenti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        int id = (await new SalvaVeicoloHandler(db).Handle(new SalvaVeicoloCommand(null, "Panda", null, null, null, null, null, null, 30_000, 12, null), CancellationToken.None))!.Value;

        RegistraControlloValidator controlli = new(db);
        Assert.False((await controlli.ValidateAsync(new RegistraControlloCommand(id, Oggi, null, null, []))).IsValid);
        Assert.False((await controlli.ValidateAsync(new RegistraControlloCommand(id, Oggi, null, null, [new EsitoVoceDto(999, EsitoControllo.Ok, null)]))).IsValid);

        var voce = db.VociControllo.First();
        Assert.True((await controlli.ValidateAsync(new RegistraControlloCommand(id, Oggi, null, null, [new EsitoVoceDto(voce.Id, EsitoControllo.Ok, null)]))).IsValid);

        var intervento = await new SalvaInterventoValidator(db).ValidateAsync(
            new SalvaInterventoCommand(null, id, TipoIntervento.Bollo, Oggi, null, null, 180m, null, null, Oggi.AddDays(-1), null));
        Assert.Contains(intervento.Errors, e => e.ErrorMessage == "La scadenza non può precedere la data dell'intervento.");
    }

    /// <summary>
    /// Verifica che i dati della carta di circolazione siano salvati (telaio in maiuscolo, campi vuoti a null)
    /// e che valori impossibili siano rifiutati.
    /// </summary>
    [Fact]
    public async Task Libretto_SalvatoEValidato()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        var libretto = new LibrettoDto(" zfa31200000123456 ", 1242, 51, 4, "Euro 6D", "175/65 R14 82T", "  ");

        int id = (await new SalvaVeicoloHandler(db).Handle(
            new SalvaVeicoloCommand(null, "Panda", null, null, null, null, null, null, 30_000, 12, null, Libretto: libretto),
            CancellationToken.None))!.Value;

        var salvato = (await new GetVeicoliHandler(db).Handle(new GetVeicoliQuery(), CancellationToken.None)).Single(v => v.Id == id).Libretto;
        Assert.Equal(libretto with { Telaio = "ZFA31200000123456", Colore = null }, salvato);

        var esito = await new SalvaVeicoloValidator().ValidateAsync(
            new SalvaVeicoloCommand(null, "Panda", null, null, null, null, null, null, 30_000, 12, null,
                Libretto: libretto with { Telaio = "ZFA312000001234567", Posti = 0 }));
        Assert.Equal(2, esito.Errors.Count);
    }

    /// <summary>
    /// Verifica km per anno, costi al km (interventi e movimenti separati, movimenti solo dal primo dato dell'auto)
    /// e spese per anno divise per tipo.
    /// </summary>
    [Fact]
    public async Task Statistiche_KmCostiEAnni()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        int id = (await new SalvaVeicoloHandler(db).Handle(new SalvaVeicoloCommand(null, "Panda", null, null, null, null, null, null, 30_000, 12, null), CancellationToken.None))!.Value;

        await new AggiungiLetturaKmHandler(db).Handle(new AggiungiLetturaKmCommand(id, new DateOnly(2025, 6, 1), 40_000), CancellationToken.None);
        await new AggiungiLetturaKmHandler(db).Handle(new AggiungiLetturaKmCommand(id, new DateOnly(2025, 12, 1), 46_000), CancellationToken.None);
        await new AggiungiLetturaKmHandler(db).Handle(new AggiungiLetturaKmCommand(id, new DateOnly(2026, 11, 1), 50_000), CancellationToken.None);

        foreach (var (tipo, data, costo) in new[]
                 {
                     (TipoIntervento.Tagliando, new DateOnly(2025, 7, 1), 300m),
                     (TipoIntervento.Bollo, new DateOnly(2026, 1, 10), 200m),
                     (TipoIntervento.Tagliando, new DateOnly(2026, 7, 1), 500m)
                 })
            await new SalvaInterventoHandler(db).Handle(new SalvaInterventoCommand(null, id, tipo, data, null, null, costo, null, null, null, null), CancellationToken.None);

        db.Movimenti.AddRange(
            new Movimento { Tipo = TipoMovimento.Uscita, Data = new DateOnly(2025, 1, 1), Importo = 999m, Descrizione = "Prima dell'auto", CategoriaId = Categoria.IdAuto },
            new Movimento { Tipo = TipoMovimento.Uscita, Data = new DateOnly(2026, 3, 1), Importo = 1_000m, Descrizione = "Benzina", CategoriaId = Categoria.IdAuto });
        await db.SaveChangesAsync();

        var s = await new GetStatisticheVeicoloHandler(db, RicorrenzeServiceTests.Oggi(2026, 11, 3))
            .Handle(new GetStatisticheVeicoloQuery(id), CancellationToken.None);

        Assert.NotNull(s);
        Assert.Equal((new DateOnly(2025, 6, 1), 10_000), (s.Dal!.Value, s.KmPercorsi!.Value));
        Assert.Equal((0.1m, 0.1m), (s.CostoKmInterventi!.Value, s.CostoKmMovimenti!.Value));

        Assert.Equal([2025, 2026], s.Anni.Select(a => a.Anno));
        Assert.Equal((6_000, 300m, 0m), (s.Anni[0].KmPercorsi!.Value, s.Anni[0].Interventi, s.Anni[0].MovimentiAuto));
        Assert.Equal((4_000, 700m, 1_000m), (s.Anni[1].KmPercorsi!.Value, s.Anni[1].Interventi, s.Anni[1].MovimentiAuto));
        Assert.Equal([new SpesaTipoDto(TipoIntervento.Tagliando, 500m), new SpesaTipoDto(TipoIntervento.Bollo, 200m)], s.Anni[1].InterventiPerTipo);
    }

    #endregion
}
