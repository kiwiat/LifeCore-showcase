using LifeCore.Data;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Movimenti.Services;

namespace LifeCoreTests.Features.Movimenti;

public class MovimentiQueryTests
{
    /// <summary>
    /// Verifica che il saldo sia saldo iniziale + entrate - uscite.
    /// </summary>
    [Fact]
    public async Task GetSaldo_CalcolaSaldoDaiMovimenti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        await new ImpostaSaldoInizialeHandler(db).Handle(
            new ImpostaSaldoInizialeCommand(1000m),
            CancellationToken.None);

        db.Movimenti.AddRange(
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 27), 1850m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 3), 120.50m),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 9), 29.50m));
        await db.SaveChangesAsync();

        SaldoDto saldo = await new GetSaldoHandler(new CalcoloSaldi(db)).Handle(
            new GetSaldoQuery(),
            CancellationToken.None);

        var conto = saldo.Conti.Single(c => c.Id == Conto.IdPrincipale);

        Assert.Equal(1000m, conto.SaldoIniziale);
        Assert.Equal(1850m, conto.Entrate);
        Assert.Equal(150m, conto.Uscite);
        Assert.Equal(2700m, conto.Saldo);
        Assert.Equal(2700m, saldo.Liquidita);
        Assert.Equal(2700m, saldo.Patrimonio);
    }

    /// <summary>
    /// Verifica che senza movimenti il saldo coincida con il saldo iniziale.
    /// </summary>
    [Fact]
    public async Task GetSaldo_SenzaMovimenti_RestituisceSaldoIniziale()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        SaldoDto saldo = await new GetSaldoHandler(new CalcoloSaldi(db)).Handle(
            new GetSaldoQuery(),
            CancellationToken.None);

        Assert.Equal(2, saldo.Conti.Count);
        Assert.All(saldo.Conti, c => Assert.Equal(0m, c.Saldo));
        Assert.Equal(0m, saldo.Patrimonio);
    }

    /// <summary>
    /// Verifica ordinamento dal più recente, paginazione e
    /// totali calcolati su tutti i movimenti filtrati, non solo sulla pagina.
    /// </summary>
    [Fact]
    public async Task GetMovimenti_PaginaETotaliSuTuttiIFiltrati()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Movimenti.AddRange(
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 1), 10m, "Primo"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 2), 20m, "Secondo"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 3), 30m, "Terzo"),
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 4), 100m, "Quarto"));
        await db.SaveChangesAsync();

        MovimentiPaginatiDto risultato = await new GetMovimentiHandler(db).Handle(
            new GetMovimentiQuery(Pagina: 2, DimensionePagina: 2),
            CancellationToken.None);

        Assert.Equal(4, risultato.TotaleElementi);
        Assert.Equal(100m, risultato.TotaleEntrate);
        Assert.Equal(60m, risultato.TotaleUscite);
        Assert.Equal(["Secondo", "Primo"], risultato.Elementi.Select(m => m.Descrizione));
        Assert.Equal("Spesa alimentare", risultato.Elementi[0].Categoria);
    }

    /// <summary>
    /// Verifica i filtri per tipo, intervallo di date e testo.
    /// </summary>
    [Fact]
    public async Task GetMovimenti_ApplicaFiltri()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Movimenti.AddRange(
            MovimentiTestDb.Uscita(new DateOnly(2026, 9, 30), 10m, "Esselunga settembre"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 5), 20m, "Esselunga ottobre"),
            MovimentiTestDb.Uscita(new DateOnly(2026, 10, 6), 30m, "Benzina"),
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 7), 100m, "Esselunga rimborso"));
        await db.SaveChangesAsync();

        MovimentiPaginatiDto risultato = await new GetMovimentiHandler(db).Handle(
            new GetMovimentiQuery(
                Tipo: TipoMovimento.Uscita,
                Dal: new DateOnly(2026, 10, 1),
                Al: new DateOnly(2026, 10, 31),
                // Su SQL Server la ricerca ignora le maiuscole; il provider InMemory no.
                Testo: "Esselunga"),
            CancellationToken.None);

        MovimentoDto movimento = Assert.Single(risultato.Elementi);
        Assert.Equal("Esselunga ottobre", movimento.Descrizione);
        Assert.Equal(20m, risultato.TotaleUscite);
        Assert.Equal(0m, risultato.TotaleEntrate);
    }
}
