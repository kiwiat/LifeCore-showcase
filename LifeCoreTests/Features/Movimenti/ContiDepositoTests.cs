using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Movimenti.Services;
using LifeCore.Features.Movimenti.Validators;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Features.Statistiche.Queries;
using LifeCoreTests.Features.Ricorrenze;

namespace LifeCoreTests.Features.Movimenti;

public class ContiDepositoTests
{
    private static CreaMovimentoCommand Pac(decimal importo, DateOnly data, int da = Conto.IdPrincipale, int? a = Conto.IdDeposito) =>
        new(TipoMovimento.Trasferimento, data, importo, "PAC ETF", Categoria.IdInvestimento, null,
            ContoId: da, ContoDestinazioneId: a);

    private static CreaMovimentoCommand Spesa(decimal importo, DateOnly data, bool roundUp = false, bool saveback = false) =>
        new(TipoMovimento.Uscita, data, importo, "Spesa", MovimentiTestDb.IdSpesaAlimentare, null, roundUp, saveback);

    private static async Task<SaldoDto> SaldiAsync(AppDbContext db) =>
        await new GetSaldoHandler(new CalcoloSaldi(db)).Handle(new GetSaldoQuery(), CancellationToken.None);

    /// <summary>
    /// Verifica la regola del saveback: 1% arrotondato al centesimo.
    /// </summary>
    [Theory]
    [InlineData(14.30, 0.14)]
    [InlineData(49.90, 0.50)]
    [InlineData(100, 1.00)]
    [InlineData(0, 0)]
    public void Saveback_UnoPerCento(decimal importo, decimal atteso)
    {
        Assert.Equal(atteso, Saveback.Calcola(importo));
    }

    /// <summary>
    /// Verifica che il PAC sposti soldi dalla liquidità al deposito senza cambiare il patrimonio,
    /// che il round-up faccia lo stesso e che il saveback faccia crescere solo il deposito.
    /// </summary>
    [Fact]
    public async Task Saldi_TrasferimentiRoundUpESaveback()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        await handler.Handle(new(TipoMovimento.Entrata, new DateOnly(2026, 11, 1), 2000m, "Stipendio", MovimentiTestDb.IdStipendio, null), CancellationToken.None);
        await handler.Handle(Pac(300m, new DateOnly(2026, 11, 5)), CancellationToken.None);
        await handler.Handle(Spesa(14.30m, new DateOnly(2026, 11, 6), roundUp: true, saveback: true), CancellationToken.None);

        var saldi = await SaldiAsync(db);
        var liquidita = saldi.Conti.Single(c => c.Id == Conto.IdPrincipale);
        var deposito = saldi.Conti.Single(c => c.Id == Conto.IdDeposito);

        Assert.Equal(2000m - 300m - 14.30m - 0.70m, liquidita.Saldo);
        Assert.Equal(300m + 0.70m + 0.14m, deposito.Saldo);
        Assert.Equal(300m, deposito.TrasferitoIn);
        Assert.Equal(0.14m, deposito.SavebackIn);

        // Patrimonio: cala solo della spesa, cresce del saveback regalato dalla banca.
        Assert.Equal(2000m - 14.30m + 0.14m, saldi.Patrimonio);
    }

    /// <summary>
    /// Verifica che il saldo iniziale con data escluda i movimenti precedenti di quel conto:
    /// il capitale versato letto oggi nella banca comprende già i round-up passati.
    /// </summary>
    [Fact]
    public async Task SaldoInizialeConData_EscludeIMovimentiPrecedenti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        await handler.Handle(Spesa(9.80m, new DateOnly(2026, 10, 20), roundUp: true), CancellationToken.None);
        // Stesso giorno del saldo iniziale: già compreso nella cifra letta in banca.
        await handler.Handle(Spesa(13.80m, new DateOnly(2026, 11, 1), roundUp: true), CancellationToken.None);
        await handler.Handle(Spesa(4.50m, new DateOnly(2026, 11, 2), roundUp: true), CancellationToken.None);

        await new ImpostaSaldoInizialeHandler(db).Handle(
            new ImpostaSaldoInizialeCommand(8650m, Conto.IdDeposito, new DateOnly(2026, 11, 1)),
            CancellationToken.None);

        var deposito = (await SaldiAsync(db)).Conti.Single(c => c.Id == Conto.IdDeposito);

        Assert.Equal(new DateOnly(2026, 11, 1), deposito.DataSaldoIniziale);
        Assert.Equal(8650m + 0.50m, deposito.Saldo);
    }

    /// <summary>
    /// Verifica che round-up e saveback non si applichino a entrate e trasferimenti,
    /// e che un trasferimento senza conto di arrivo, o verso lo stesso conto, sia rifiutato.
    /// </summary>
    [Fact]
    public async Task Trasferimenti_RegoleEValidazione()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreaMovimentoHandler(db).Handle(
            Pac(100.40m, new DateOnly(2026, 11, 5)) with { ApplicaRoundUp = true, ApplicaSaveback = true },
            CancellationToken.None);

        var movimento = await db.Movimenti.FindAsync(id);
        Assert.Equal((0m, 0m), (movimento!.RoundUp, movimento.Saveback));
        Assert.Equal(Conto.IdDeposito, movimento.ContoDestinazioneId);

        CreaMovimentoValidator validator = new(db);

        Assert.True((await validator.ValidateAsync(Pac(100m, new DateOnly(2026, 11, 5)))).IsValid);

        var senzaArrivo = await validator.ValidateAsync(Pac(100m, new DateOnly(2026, 11, 5), a: null));
        Assert.Contains(senzaArrivo.Errors, e => e.ErrorMessage == "Indica il conto di arrivo del trasferimento.");

        var stessoConto = await validator.ValidateAsync(Pac(100m, new DateOnly(2026, 11, 5), a: Conto.IdPrincipale));
        Assert.Contains(stessoConto.Errors, e => e.ErrorMessage == "Il conto di arrivo deve essere diverso da quello di partenza.");

        var categoriaSbagliata = await validator.ValidateAsync(Pac(100m, new DateOnly(2026, 11, 5)) with { CategoriaId = MovimentiTestDb.IdSpesaAlimentare });
        Assert.Contains(categoriaSbagliata.Errors, e => e.PropertyName == nameof(CreaMovimentoCommand.CategoriaId));

        var contoInesistente = await validator.ValidateAsync(Spesa(10m, new DateOnly(2026, 11, 5)) with { ContoId = 99 });
        Assert.Contains(contoInesistente.Errors, e => e.ErrorMessage == "Il conto non esiste.");
    }

    /// <summary>
    /// Verifica il filtro per conto e i totali di trasferimenti e saveback nell'elenco.
    /// </summary>
    [Fact]
    public async Task Elenco_FiltroPerContoETotali()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        await handler.Handle(Pac(300m, new DateOnly(2026, 11, 5)), CancellationToken.None);
        await handler.Handle(Spesa(49.90m, new DateOnly(2026, 11, 6), saveback: true), CancellationToken.None);

        var deposito = await new GetMovimentiHandler(db).Handle(new GetMovimentiQuery(ContoId: Conto.IdDeposito), CancellationToken.None);
        var tutti = await new GetMovimentiHandler(db).Handle(new GetMovimentiQuery(), CancellationToken.None);

        var pac = Assert.Single(deposito.Elementi);
        Assert.Equal("Deposito ETF", pac.ContoDestinazione);
        Assert.Equal(300m, tutti.TotaleTrasferimenti);
        Assert.Equal(0.50m, tutti.TotaleSaveback);
    }

    /// <summary>
    /// Verifica che il PAC ricorrente generi trasferimenti verso il deposito,
    /// e che una spesa ricorrente porti il saveback ai movimenti generati.
    /// </summary>
    [Fact]
    public async Task Ricorrenze_TrasferimentiESaveback()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.AddRange(
            new Ricorrenza
            {
                Descrizione = "PAC ETF", Tipo = TipoMovimento.Trasferimento, Importo = 300m, CategoriaId = Categoria.IdInvestimento,
                Frequenza = FrequenzaRicorrenza.Mensile, DataInizio = new DateOnly(2026, 11, 5), Automatica = true,
                ContoId = Conto.IdPrincipale, ContoDestinazioneId = Conto.IdDeposito
            },
            new Ricorrenza
            {
                Descrizione = "Netflix", Tipo = TipoMovimento.Uscita, Importo = 12.99m, CategoriaId = 6,
                Frequenza = FrequenzaRicorrenza.Mensile, DataInizio = new DateOnly(2026, 11, 3), Automatica = true,
                ApplicaSaveback = true
            });
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 11, 10)).GeneraAsync(CancellationToken.None);

        var pac = db.Movimenti.Single(m => m.Tipo == TipoMovimento.Trasferimento);
        Assert.Equal((Conto.IdPrincipale, (int?)Conto.IdDeposito), (pac.ContoId, pac.ContoDestinazioneId));

        var netflix = db.Movimenti.Single(m => m.Tipo == TipoMovimento.Uscita);
        Assert.Equal(0.13m, netflix.Saveback);
    }

    /// <summary>
    /// Verifica le statistiche: il PAC non è una spesa né riduce il risparmio,
    /// il saveback è risparmio, l'investito somma PAC, round-up e saveback
    /// e l'andamento ha il deposito; la previsione ignora i PAC futuri.
    /// </summary>
    [Fact]
    public async Task Statistiche_InvestimentiNonSonoSpese()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();
        CreaMovimentoHandler handler = new(db);

        await handler.Handle(new(TipoMovimento.Entrata, new DateOnly(2026, 11, 1), 2000m, "Stipendio", MovimentiTestDb.IdStipendio, null), CancellationToken.None);
        await handler.Handle(Pac(300m, new DateOnly(2026, 11, 2)), CancellationToken.None);
        await handler.Handle(Spesa(14.30m, new DateOnly(2026, 11, 3), roundUp: true, saveback: true), CancellationToken.None);

        // PAC ricorrente il 20: non deve entrare nelle uscite previste.
        db.Ricorrenze.Add(new Ricorrenza
        {
            Descrizione = "PAC ETF", Tipo = TipoMovimento.Trasferimento, Importo = 300m, CategoriaId = Categoria.IdInvestimento,
            Frequenza = FrequenzaRicorrenza.Mensile, DataInizio = new DateOnly(2026, 11, 20), Automatica = true,
            ContoDestinazioneId = Conto.IdDeposito
        });
        await db.SaveChangesAsync();

        var stat = await new GetStatisticheHandler(db, RicorrenzeServiceTests.Oggi(2026, 11, 10), new CalcoloSaldi(db))
            .Handle(new GetStatisticheQuery(), CancellationToken.None);

        Assert.Equal(14.30m, stat.MeseAnalizzato.Uscite);
        Assert.Equal(2000m + 0.14m - 14.30m, stat.MeseAnalizzato.Risparmio);
        Assert.Equal(0.14m, stat.MeseAnalizzato.Saveback);
        Assert.Equal(new InvestimentiDto(300m, 0.70m, 0.14m, 300.84m, 300.84m, 300.84m, 300.84m), stat.Investimenti);

        var novembre = stat.Andamento[^1];
        Assert.Equal(2000m - 300m - 14.30m - 0.70m, novembre.SaldoFineMese);
        Assert.Equal(300.84m, novembre.SaldoDepositoFineMese);
        Assert.Equal(300.84m, novembre.Investito);

        Assert.Equal(0m, stat.Previsione!.UsciteRicorrentiAttese);
        Assert.DoesNotContain(stat.UscitePerCategoria, c => c.Nome == "Investimento");
    }
}
