using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Movimenti.Services;
using LifeCore.Features.Ricorrenze.Commands;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Features.Statistiche.Queries;
using LifeCoreTests.Features.Ricorrenze;

namespace LifeCoreTests.Features.Movimenti;

public class RoundUpTests
{
    private static CreaMovimentoCommand Uscita(decimal importo, bool roundUp = true, TipoMovimento tipo = TipoMovimento.Uscita) =>
        new(tipo, new DateOnly(2026, 10, 20), importo, "Spesa", tipo == TipoMovimento.Uscita ? 3 : MovimentiTestDb.IdStipendio, null, roundUp);

    /// <summary>
    /// Verifica la regola: differenza fino all'euro successivo, un euro intero per le cifre tonde.
    /// </summary>
    [Theory]
    [InlineData(14.20, 0.80)]
    [InlineData(14.30, 0.70)]
    [InlineData(14.95, 0.05)]
    [InlineData(14.01, 0.99)]
    [InlineData(15.00, 1.00)]
    [InlineData(2, 1.00)]
    [InlineData(0, 0)]
    public void Calcola_ArrotondaAllEuroSuccessivo(decimal importo, decimal atteso)
    {
        Assert.Equal(atteso, RoundUp.Calcola(importo));
    }

    /// <summary>
    /// Verifica che il round-up venga salvato sulle uscite con la spunta,
    /// mai sulle entrate e mai senza spunta.
    /// </summary>
    [Fact]
    public async Task Crea_ApplicaRoundUpSoloAlleUsciteConSpunta()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        var conSpunta = await db.Movimenti.FindAsync(await handler.Handle(Uscita(14.30m), CancellationToken.None));
        var senzaSpunta = await db.Movimenti.FindAsync(await handler.Handle(Uscita(14.30m, roundUp: false), CancellationToken.None));
        var entrata = await db.Movimenti.FindAsync(await handler.Handle(Uscita(100.50m, tipo: TipoMovimento.Entrata), CancellationToken.None));

        Assert.Equal((true, 0.70m), (conSpunta!.ApplicaRoundUp, conSpunta.RoundUp));
        Assert.Equal((false, 0m), (senzaSpunta!.ApplicaRoundUp, senzaSpunta.RoundUp));
        Assert.Equal((false, 0m), (entrata!.ApplicaRoundUp, entrata.RoundUp));
    }

    /// <summary>
    /// Verifica che modificando importo o spunta il round-up venga ricalcolato.
    /// </summary>
    [Fact]
    public async Task Modifica_RicalcolaRoundUp()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreaMovimentoHandler(db).Handle(Uscita(14.30m), CancellationToken.None);
        ModificaMovimentoHandler handler = new(db);

        await handler.Handle(new ModificaMovimentoCommand(id, TipoMovimento.Uscita, new DateOnly(2026, 10, 20), 9.80m, "Spesa", 3, null, true), CancellationToken.None);
        Assert.Equal(0.20m, (await db.Movimenti.FindAsync(id))!.RoundUp);

        await handler.Handle(new ModificaMovimentoCommand(id, TipoMovimento.Uscita, new DateOnly(2026, 10, 20), 9.80m, "Spesa", 3, null, false), CancellationToken.None);
        Assert.Equal(0m, (await db.Movimenti.FindAsync(id))!.RoundUp);
    }

    /// <summary>
    /// Verifica che il saldo tolga i round-up e che l'elenco ne riporti il totale.
    /// </summary>
    [Fact]
    public async Task SaldoEElenco_TengonoContoDeiRoundUp()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        await handler.Handle(Uscita(100m, tipo: TipoMovimento.Entrata), CancellationToken.None);
        await handler.Handle(Uscita(14.30m), CancellationToken.None);
        await handler.Handle(Uscita(9.80m), CancellationToken.None);

        SaldoDto saldo = await new GetSaldoHandler(new CalcoloSaldi(db)).Handle(new GetSaldoQuery(), CancellationToken.None);

        var conto = saldo.Conti.Single(c => c.Id == Conto.IdPrincipale);
        var deposito = saldo.Conti.Single(c => c.Id == Conto.IdDeposito);

        // Il round-up esce dal conto ed entra nel deposito: il patrimonio cala solo delle spese.
        Assert.Equal(24.10m, conto.Uscite);
        Assert.Equal(0.90m, conto.RoundUpOut);
        Assert.Equal(100m - 24.10m - 0.90m, conto.Saldo);
        Assert.Equal(0.90m, deposito.Saldo);
        Assert.Equal(100m - 24.10m, saldo.Patrimonio);

        var pagina = await new GetMovimentiHandler(db).Handle(new GetMovimentiQuery(), CancellationToken.None);

        Assert.Equal(0.90m, pagina.TotaleRoundUp);
        Assert.Contains(pagina.Elementi, m => m.ApplicaRoundUp && m.RoundUp == 0.70m);
    }

    /// <summary>
    /// Verifica che i movimenti generati dalle ricorrenze e quelli confermati
    /// abbiano il round-up, calcolato sull'importo effettivo.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_PassanoIlRoundUpAiMovimenti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza automatica = RicorrenzeServiceTests.Rata();
        automatica.ApplicaRoundUp = true;

        Ricorrenza daConfermare = RicorrenzeServiceTests.Rata(automatica: false, numero: 1);
        daConfermare.ApplicaRoundUp = true;

        db.Ricorrenze.AddRange(automatica, daConfermare);
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 7, 20)).GeneraAsync(CancellationToken.None);

        Assert.Equal(0.10m, Assert.Single(db.Movimenti).RoundUp);

        var proposta = Assert.Single(db.MovimentiDaConfermare);
        Assert.True(proposta.ApplicaRoundUp);

        await new ConfermaMovimentoHandler(db).Handle(new ConfermaMovimentoCommand(proposta.Id, 52.40m, null), CancellationToken.None);

        Assert.Contains(db.Movimenti, m => m.Importo == 52.40m && m.RoundUp == 0.60m);
    }

    /// <summary>
    /// Verifica che una ricorrenza di entrata non possa avere il round-up.
    /// </summary>
    [Fact]
    public async Task CreaRicorrenza_Entrata_IgnoraRoundUp()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreaRicorrenzaHandler(db, new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 1, 1)))
            .Handle(new CreaRicorrenzaCommand(
                "Stipendio", TipoMovimento.Entrata, 1800m, MovimentiTestDb.IdStipendio, null,
                LifeCore.Features.Ricorrenze.Enums.FrequenzaRicorrenza.Mensile, new DateOnly(2026, 2, 27), null, null, true, ApplicaRoundUp: true),
                CancellationToken.None);

        Assert.False((await db.Ricorrenze.FindAsync(id))!.ApplicaRoundUp);
    }

    /// <summary>
    /// Verifica che nelle statistiche il round-up non sia una spesa ma sia
    /// compreso nel risparmio, riduca il saldo e venga accumulato per mese, anno e totale.
    /// </summary>
    [Fact]
    public async Task Statistiche_RoundUpComeRisparmioInvestito()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Movimento Pagamento(DateOnly data, decimal importo)
        {
            var m = MovimentiTestDb.Uscita(data, importo);
            m.ImpostaPagamentoCarta(roundUp: true, saveback: false);
            return m;
        }

        db.Movimenti.AddRange(
            MovimentiTestDb.Entrata(new DateOnly(2026, 10, 1), 1000m),
            Pagamento(new DateOnly(2026, 10, 5), 14.30m),
            Pagamento(new DateOnly(2026, 3, 5), 9.50m),
            Pagamento(new DateOnly(2025, 12, 5), 4.75m));
        await db.SaveChangesAsync();

        var stat = await new GetStatisticheHandler(db, RicorrenzeServiceTests.Oggi(2026, 10, 20), new CalcoloSaldi(db))
            .Handle(new GetStatisticheQuery(), CancellationToken.None);

        Assert.Equal(14.30m, stat.MeseAnalizzato.Uscite);
        Assert.Equal(1000m - 14.30m, stat.MeseAnalizzato.Risparmio);
        Assert.Equal(0.70m, stat.MeseAnalizzato.RoundUp);

        Assert.Equal(new InvestimentiDto(0m, 0.70m, 0m, 0.70m, 1.20m, 1.45m, 1.45m), stat.Investimenti);

        var ottobre = stat.Andamento[^1];
        Assert.Equal(0.70m, ottobre.RoundUp);
        Assert.Equal(1000m - 14.30m - 9.50m - 4.75m - 1.45m, ottobre.SaldoFineMese);
        Assert.Equal(1.45m, ottobre.SaldoDepositoFineMese);
    }
}
