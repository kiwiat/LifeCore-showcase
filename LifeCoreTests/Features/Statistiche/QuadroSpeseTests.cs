using System.Xml.Linq;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Statistiche.Queries;
using LifeCore.Features.Statistiche.Services;
using LifeCoreTests.Features.Movimenti;
using LifeCoreTests.Features.Ricorrenze;

namespace LifeCoreTests.Features.Statistiche;

public class QuadroSpeseTests
{
    private static Task<QuadroSpeseDto> QuadroAsync(AppDbContext db) =>
        new GetQuadroSpeseHandler(db, RicorrenzeServiceTests.Oggi(2026, 12, 15))
            .Handle(new GetQuadroSpeseQuery(), CancellationToken.None);

    /// <summary>
    /// Conta tutte le uscite fino a oggi, compresi i mesi vuoti; restano fuori entrate,
    /// trasferimenti al deposito, round-up e uscite con data futura.
    /// </summary>
    [Fact]
    public async Task Quadro_SoloUsciteFinoAOggi()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var ristorante = MovimentiTestDb.Uscita(new DateOnly(2026, 12, 15), 70m);
        ristorante.CategoriaId = 5;
        ristorante.RoundUp = 1m;

        db.Movimenti.AddRange(
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 22), 20m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 12, 1), 10m),
            ristorante,
            MovimentiTestDb.Uscita(new DateOnly(2026, 12, 16), 500m),
            MovimentiTestDb.Entrata(new DateOnly(2026, 12, 14), 3000m),
            new Movimento
            {
                Tipo = TipoMovimento.Trasferimento, Data = new DateOnly(2026, 12, 10), Importo = 50m,
                Descrizione = "ETF", CategoriaId = 15, ContoDestinazioneId = Conto.IdDeposito
            });
        await db.SaveChangesAsync();

        var quadro = await QuadroAsync(db);

        Assert.Equal(new DateOnly(2026, 10, 22), quadro.Dal);
        Assert.Equal(new DateOnly(2026, 12, 15), quadro.Al);
        Assert.Equal((3, 100m), (quadro.Numero, quadro.Totale));
        Assert.Equal([new("Ristoranti", 70m), new("Spesa alimentare", 30m)], quadro.Categorie);
        Assert.Equal([new(2026, 10, 20m), new(2026, 11, 0m), new(2026, 12, 80m)], quadro.Mesi);
    }

    /// <summary>
    /// Senza uscite il quadro è vuoto e non c'è niente da disegnare.
    /// </summary>
    [Fact]
    public async Task Quadro_SenzaUscite_Vuoto()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var quadro = await QuadroAsync(db);

        Assert.Null(quadro.Dal);
        Assert.Equal(0, quadro.Numero);
        Assert.Throws<ArgumentException>(() => GraficoSpese.Svg(quadro));
    }

    /// <summary>
    /// L'SVG è XML valido anche con caratteri speciali nei nomi, con importi e percentuali in italiano
    /// e al massimo dodici mesi.
    /// </summary>
    [Fact]
    public void Svg_ValidoConTestiProtettiEUltimiDodiciMesi()
    {
        var mesi = Enumerable.Range(0, 14)
            .Select(i => new DateOnly(2025, 11, 1).AddMonths(i))
            .Select(m => new TotaleMeseDto(m.Year, m.Month, 100m))
            .ToList();

        QuadroSpeseDto quadro = new(
            new DateOnly(2025, 11, 1), new DateOnly(2026, 12, 15), 14, 1400m,
            [new("Casa & <giardino>", 1050.5m), new("Svago", 349.5m)], mesi);

        var testi = XDocument.Parse(GraficoSpese.Svg(quadro))
            .Descendants()
            .Where(e => e.Name.LocalName == "text")
            .Select(e => e.Value)
            .ToList();

        Assert.Contains("Casa & <giardino>", testi);
        Assert.Contains("1.050,50 € · 75%", testi);
        Assert.Contains("Per mese (ultimi 12)", testi);
        Assert.Equal(GraficoSpese.MesiMostrati, testi.Count(t => t == "100 €"));
    }
}
