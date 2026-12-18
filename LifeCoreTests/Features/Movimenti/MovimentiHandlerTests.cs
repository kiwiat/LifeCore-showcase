using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;

namespace LifeCoreTests.Features.Movimenti;

public class MovimentiHandlerTests
{
    /// <summary>
    /// Verifica che un movimento creato a mano venga salvato
    /// sul conto principale con origine Manuale e descrizione ripulita.
    /// </summary>
    [Fact]
    public async Task Crea_SalvaMovimentoManuale()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        CreaMovimentoHandler handler = new(db);

        int id = await handler.Handle(
            new CreaMovimentoCommand(
                TipoMovimento.Uscita,
                new DateOnly(2026, 10, 20),
                21m,
                "  Claude  ",
                6,
                null),
            CancellationToken.None);

        Movimento? movimento = await db.Movimenti.FindAsync(id);

        Assert.NotNull(movimento);
        Assert.Equal("Claude", movimento.Descrizione);
        Assert.Equal(OrigineMovimento.Manuale, movimento.Origine);
        Assert.Equal(Conto.IdPrincipale, movimento.ContoId);
    }

    /// <summary>
    /// Verifica che la modifica aggiorni i dati ma non l'origine né la fattura collegata.
    /// </summary>
    [Fact]
    public async Task Modifica_AggiornaDatiMantenendoOrigine()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Movimento movimento = MovimentiTestDb.Uscita(new DateOnly(2026, 10, 1), 50m);
        movimento.Origine = OrigineMovimento.Fattura;
        movimento.FatturaId = 7;
        db.Movimenti.Add(movimento);
        await db.SaveChangesAsync();

        ModificaMovimentoHandler handler = new(db);

        bool trovato = await handler.Handle(
            new ModificaMovimentoCommand(
                movimento.Id,
                TipoMovimento.Uscita,
                new DateOnly(2026, 10, 2),
                55m,
                "Corretta",
                Categoria.IdBollette,
                "nota"),
            CancellationToken.None);

        Assert.True(trovato);
        Assert.Equal(55m, movimento.Importo);
        Assert.Equal(new DateOnly(2026, 10, 2), movimento.Data);
        Assert.Equal(OrigineMovimento.Fattura, movimento.Origine);
        Assert.Equal(7, movimento.FatturaId);
    }

    /// <summary>
    /// Verifica che modifica ed eliminazione di un movimento inesistente restituiscano false.
    /// </summary>
    [Fact]
    public async Task ModificaEElimina_MovimentoInesistente_RestituisconoFalse()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        bool modificato = await new ModificaMovimentoHandler(db).Handle(
            new ModificaMovimentoCommand(99, TipoMovimento.Uscita, new DateOnly(2026, 1, 1), 1m, "x", 3, null),
            CancellationToken.None);

        bool eliminato = await new EliminaMovimentoHandler(db).Handle(
            new EliminaMovimentoCommand(99),
            CancellationToken.None);

        Assert.False(modificato);
        Assert.False(eliminato);
    }

    /// <summary>
    /// Verifica che l'eliminazione rimuova il movimento.
    /// </summary>
    [Fact]
    public async Task Elimina_RimuoveMovimento()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Movimento movimento = MovimentiTestDb.Uscita(new DateOnly(2026, 10, 1), 10m);
        db.Movimenti.Add(movimento);
        await db.SaveChangesAsync();

        bool eliminato = await new EliminaMovimentoHandler(db).Handle(
            new EliminaMovimentoCommand(movimento.Id),
            CancellationToken.None);

        Assert.True(eliminato);
        Assert.Empty(db.Movimenti);
    }

    /// <summary>
    /// Verifica che il saldo iniziale venga aggiornato sul conto principale.
    /// </summary>
    [Fact]
    public async Task ImpostaSaldoIniziale_AggiornaContoPrincipale()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        await new ImpostaSaldoInizialeHandler(db).Handle(
            new ImpostaSaldoInizialeCommand(1500.25m),
            CancellationToken.None);

        Conto? conto = await db.Conti.FindAsync(Conto.IdPrincipale);

        Assert.NotNull(conto);
        Assert.Equal(1500.25m, conto.SaldoIniziale);
    }
}
