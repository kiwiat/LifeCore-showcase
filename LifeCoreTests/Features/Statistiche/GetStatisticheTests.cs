using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Services;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Statistiche.Queries;
using LifeCore.Features.Statistiche.Validators;
using LifeCoreTests.Features.Movimenti;
using LifeCoreTests.Features.Ricorrenze;

namespace LifeCoreTests.Features.Statistiche;

public class GetStatisticheTests
{
    private static Task<StatisticheDto> StatisticheAsync(AppDbContext db, int anno, int mese, int giorno, GetStatisticheQuery? query = null) =>
        new GetStatisticheHandler(db, RicorrenzeServiceTests.Oggi(anno, mese, giorno), new CalcoloSaldi(db))
            .Handle(query ?? new GetStatisticheQuery(), CancellationToken.None);

    /// <summary>
    /// Verifica risparmio e tasso di risparmio del mese, e il confronto
    /// con il mese precedente e con la media dei tre mesi precedenti.
    /// </summary>
    [Fact]
    public async Task Mese_CalcolaRisparmioETassoConConfronti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Movimenti.AddRange(
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 27), 2000m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 5), 1500m),
            MovimentiTestDb.Entrata(new DateOnly(2026, 9, 27), 2000m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 9, 5), 1000m),
            MovimentiTestDb.Entrata(new DateOnly(2026, 8, 27), 1000m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 6, 5), 300m));
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 28);

        Assert.Equal(500m, stat.MeseAnalizzato.Risparmio);
        Assert.Equal(25m, stat.MeseAnalizzato.TassoRisparmio);
        Assert.Equal(1000m, stat.MesePrecedente.Risparmio);

        // Settembre +1000, agosto +1000, luglio 0 (giugno resta fuori).
        Assert.Equal(1000m, stat.MediaTreMesi.Entrate);
        Assert.Equal(1000m / 3, stat.MediaTreMesi.Uscite);
    }

    /// <summary>
    /// Verifica che senza entrate il tasso di risparmio non sia calcolato.
    /// </summary>
    [Fact]
    public async Task Mese_SenzaEntrate_TassoNullo()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Movimenti.Add(MovimentiTestDb.Uscita(new DateOnly(2026, 10, 5), 50m));
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 20);

        Assert.Equal(-50m, stat.MeseAnalizzato.Risparmio);
        Assert.Null(stat.MeseAnalizzato.TassoRisparmio);
    }

    /// <summary>
    /// Verifica i 12 mesi dell'andamento, anche quelli vuoti,
    /// il saldo a fine mese e la media mobile a tre mesi.
    /// </summary>
    [Fact]
    public async Task Andamento_DodiciMesiConSaldoEMediaMobile()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        await new ImpostaSaldoInizialeHandler(db).Handle(new ImpostaSaldoInizialeCommand(1000m), CancellationToken.None);

        db.Movimenti.AddRange(
            MovimentiTestDb.Entrata(new DateOnly(2024, 5, 1), 500m),
            MovimentiTestDb.Entrata(new DateOnly(2026, 8, 1), 300m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 9, 1), 600m),
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 1), 900m));
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 20);

        Assert.Equal(12, stat.Andamento.Count);
        Assert.Equal((2025, 11), (stat.Andamento[0].Anno, stat.Andamento[0].Mese));

        AndamentoMeseDto ottobre = stat.Andamento[^1];
        Assert.Equal((2026, 10), (ottobre.Anno, ottobre.Mese));
        Assert.Equal(1000m + 500m + 300m - 600m + 900m, ottobre.SaldoFineMese);
        Assert.Equal(200m, ottobre.MediaMobileRisparmio);

        // Il movimento del 2024 è prima della finestra ma conta nel saldo.
        Assert.Equal(1500m, stat.Andamento[0].SaldoFineMese);
    }

    /// <summary>
    /// Verifica la previsione: ricorrenze ancora attese nel mese, proposte non confermate
    /// e spese manuali stimate sui giorni rimasti. Le uscite generate dalle ricorrenze
    /// non entrano nella media delle variabili.
    /// </summary>
    [Fact]
    public async Task Previsione_SommaRicorrenzeAtteseEVariabili()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        // 10 giorni di storico, dal 1 al 10 ottobre: 100 € di spese manuali.
        db.Movimenti.AddRange(
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 1), 1000m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 2), 60m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 10), 40m));

        Movimento daRicorrenza = MovimentiTestDb.Uscita(new DateOnly(2026, 10, 3), 500m);
        daRicorrenza.Origine = OrigineMovimento.Ricorrenza;
        db.Movimenti.Add(daRicorrenza);

        // Affitto il 25: ancora da registrare.
        db.Ricorrenze.Add(new Ricorrenza
        {
            Descrizione = "Affitto",
            Tipo = TipoMovimento.Uscita,
            Importo = 700m,
            CategoriaId = 1,
            Frequenza = FrequenzaRicorrenza.Mensile,
            DataInizio = new DateOnly(2026, 9, 25),
            OccorrenzeGenerate = 1,
            Automatica = true
        });

        // Stipendio da confermare.
        db.MovimentiDaConfermare.Add(new MovimentoDaConfermare
        {
            RicorrenzaId = 99,
            Occorrenza = 1,
            Data = new DateOnly(2026, 10, 9),
            Tipo = TipoMovimento.Entrata,
            Importo = 1800m,
            Descrizione = "Stipendio",
            CategoriaId = MovimentiTestDb.IdStipendio
        });
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 10);

        PrevisioneDto previsione = Assert.IsType<PrevisioneDto>(stat.Previsione);
        Assert.Equal(1800m, previsione.EntrateAttese);
        Assert.Equal(700m, previsione.UsciteRicorrentiAttese);
        Assert.Equal(10m, previsione.MediaGiornalieraVariabile);
        Assert.Equal(21, previsione.GiorniRimanenti);
        Assert.Equal(210m, previsione.UsciteVariabiliStimate);
        Assert.Equal(1000m + 1800m - 600m - 700m - 210m, previsione.RisparmioPrevisto);
    }

    /// <summary>
    /// Verifica che per un mese passato non ci sia la previsione.
    /// </summary>
    [Fact]
    public async Task MesePassato_SenzaPrevisione()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var stat = await StatisticheAsync(db, 2026, 10, 20, new GetStatisticheQuery(2026, 8));

        Assert.Equal((2026, 8), (stat.Anno, stat.Mese));
        Assert.Null(stat.Previsione);
    }

    /// <summary>
    /// Verifica uscite per categoria con la media dei tre mesi precedenti
    /// e le spese più grandi del mese.
    /// </summary>
    [Fact]
    public async Task Categorie_ConfrontoConMediaESpesePiuGrandi()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Movimenti.AddRange(
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 3), 120m, "Esselunga"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 4), 30m, "Coop"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 9, 3), 90m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 7, 3), 60m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 6, 3), 999m));
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 20);

        CategoriaSpesaDto spesa = Assert.Single(stat.UscitePerCategoria);
        Assert.Equal("Spesa alimentare", spesa.Nome);
        Assert.Equal(150m, spesa.Totale);
        Assert.Equal(50m, spesa.MediaTreMesi);

        Assert.Equal(["Esselunga", "Coop"], stat.SpesePiuGrandi.Select(s => s.Descrizione));
    }

    /// <summary>
    /// Verifica impegni mensili (annuali divisi per 12), costo annuo delle
    /// ricorrenze senza fine e residuo delle rate.
    /// </summary>
    [Fact]
    public async Task Ricorrenti_ImpegniCostiAnnuiERate()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.AddRange(
            new Ricorrenza
            {
                Descrizione = "Netflix", Tipo = TipoMovimento.Uscita, Importo = 13m, CategoriaId = 6,
                Frequenza = FrequenzaRicorrenza.Mensile, DataInizio = new DateOnly(2026, 1, 3), Automatica = true
            },
            new Ricorrenza
            {
                Descrizione = "Assicurazione", Tipo = TipoMovimento.Uscita, Importo = 600m, CategoriaId = 4,
                Frequenza = FrequenzaRicorrenza.Annuale, DataInizio = new DateOnly(2026, 3, 1), Automatica = true
            },
            new Ricorrenza
            {
                Descrizione = "Stipendio", Tipo = TipoMovimento.Entrata, Importo = 1800m, CategoriaId = MovimentiTestDb.IdStipendio,
                Frequenza = FrequenzaRicorrenza.Mensile, DataInizio = new DateOnly(2026, 1, 27), Automatica = false
            },
            WithGenerate(RicorrenzeServiceTests.Rata(), 3));
        await db.SaveChangesAsync();

        var stat = await StatisticheAsync(db, 2026, 10, 20);

        Assert.Equal(Math.Round(13m + 50m + 49.90m, 2), stat.Ricorrenti.UsciteMensili);
        Assert.Equal(1800m, stat.Ricorrenti.EntrateMensili);
        Assert.Equal(1800m - stat.Ricorrenti.UsciteMensili, stat.Ricorrenti.MargineMensile);

        Assert.Equal(["Assicurazione", "Netflix"], stat.Ricorrenti.SenzaFine.Select(c => c.Descrizione));
        Assert.Equal(156m, stat.Ricorrenti.SenzaFine[1].CostoAnnuo);

        RataResiduaDto residua = Assert.Single(stat.Ricorrenti.Rate);
        Assert.Equal(7, residua.RateRimanenti);
        Assert.Equal(7 * 49.90m, residua.Residuo);
        Assert.Equal(new DateOnly(2027, 4, 15), residua.UltimaRata);
    }

    private static Ricorrenza WithGenerate(Ricorrenza ricorrenza, int generate)
    {
        ricorrenza.OccorrenzeGenerate = generate;
        return ricorrenza;
    }

    /// <summary>
    /// Verifica che anno e mese vadano indicati insieme e siano validi.
    /// </summary>
    [Fact]
    public void Validator_PeriodoNonValido_RestituisceErrori()
    {
        GetStatisticheQueryValidator validator = new();

        Assert.True(validator.Validate(new GetStatisticheQuery()).IsValid);
        Assert.True(validator.Validate(new GetStatisticheQuery(2026, 10)).IsValid);
        Assert.False(validator.Validate(new GetStatisticheQuery(2026, null)).IsValid);
        Assert.False(validator.Validate(new GetStatisticheQuery(2026, 13)).IsValid);
    }
}
