using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Queries;
using LifeCore.Features.Ricorrenze.Services;
using LifeCoreTests.Features.Movimenti;

namespace LifeCoreTests.Features.Ricorrenze;

public class RicorrenzeQueryTests
{
    /// <summary>
    /// Verifica che le proposte vengano restituite dalla più vecchia, con il nome della categoria.
    /// </summary>
    [Fact]
    public async Task GetDaConfermare_OrdinateDallaPiuVecchia()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(RicorrenzeServiceTests.Rata(automatica: false));
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 8, 20)).GeneraAsync(CancellationToken.None);

        var proposte = await new GetMovimentiDaConfermareHandler(db)
            .Handle(new GetMovimentiDaConfermareQuery(), CancellationToken.None);

        Assert.Equal([new DateOnly(2026, 7, 15), new DateOnly(2026, 8, 15)], proposte.Select(p => p.Data));
        Assert.All(proposte, p => Assert.Equal("Casa", p.Categoria));
        Assert.Equal("Rata lavatrice (1/10)", proposte[0].Descrizione);
    }

    /// <summary>
    /// Verifica che le ricorrenze attive vengano prima, ordinate per prossima scadenza,
    /// e che quelle concluse non abbiano una prossima scadenza.
    /// </summary>
    [Fact]
    public async Task GetRicorrenze_AttivePrimaPerProssimaScadenza()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza conclusa = RicorrenzeServiceTests.Rata(numero: 1);
        conclusa.Descrizione = "Conclusa";
        conclusa.OccorrenzeGenerate = 1;
        conclusa.Attiva = false;

        Ricorrenza tardi = RicorrenzeServiceTests.Rata();
        tardi.Descrizione = "Tardi";
        tardi.DataInizio = new DateOnly(2026, 12, 1);

        Ricorrenza presto = RicorrenzeServiceTests.Rata();
        presto.Descrizione = "Presto";
        presto.DataInizio = new DateOnly(2026, 11, 1);

        db.Ricorrenze.AddRange(conclusa, tardi, presto);
        await db.SaveChangesAsync();

        var elenco = await new GetRicorrenzeHandler(db).Handle(new GetRicorrenzeQuery(), CancellationToken.None);

        Assert.Equal(["Presto", "Tardi", "Conclusa"], elenco.Select(r => r.Descrizione));
        Assert.Null(elenco[^1].ProssimaData);
    }

    /// <summary>
    /// Verifica che il saldo iniziale ricrei il conto principale se manca.
    /// </summary>
    [Fact]
    public async Task ImpostaSaldoIniziale_ContoMancante_LoCrea()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Conti.Remove(db.Conti.Single(c => c.Id == Conto.IdPrincipale));
        await db.SaveChangesAsync();

        await new ImpostaSaldoInizialeHandler(db).Handle(new ImpostaSaldoInizialeCommand(250m), CancellationToken.None);

        Conto conto = db.Conti.Single(c => c.Id == Conto.IdPrincipale);
        Assert.Equal(Conto.IdPrincipale, conto.Id);
        Assert.Equal(250m, conto.SaldoIniziale);
    }
}
