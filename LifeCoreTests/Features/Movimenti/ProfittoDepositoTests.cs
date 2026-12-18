using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Movimenti.Services;

namespace LifeCoreTests.Features.Movimenti;

public class ProfittoDepositoTests
{
    private static async Task<AppDbContext> DbConVersatoAsync(decimal versato)
    {
        AppDbContext db = MovimentiTestDb.Crea();
        await new ImpostaSaldoInizialeHandler(db).Handle(
            new ImpostaSaldoInizialeCommand(versato, Conto.IdDeposito, new DateOnly(2026, 11, 1)), CancellationToken.None);
        return db;
    }

    private static async Task<SaldoDto> SaldiAsync(AppDbContext db) =>
        await new GetSaldoHandler(new CalcoloSaldi(db)).Handle(new GetSaldoQuery(), CancellationToken.None);

    /// <summary>
    /// Verifica che il profitto entri nel valore del deposito e nel patrimonio
    /// senza cambiare il versato, che valga l'ultimo inserito e che possa essere negativo.
    /// </summary>
    [Fact]
    public async Task Profitto_EntraNelPatrimonioSenzaToccareIlVersato()
    {
        await using var db = await DbConVersatoAsync(8650m);
        ImpostaProfittoHandler handler = new(db);

        await handler.Handle(new ImpostaProfittoCommand(470m, new DateOnly(2026, 11, 1)), CancellationToken.None);
        await handler.Handle(new ImpostaProfittoCommand(-1200m, new DateOnly(2026, 12, 1)), CancellationToken.None);

        var saldi = await SaldiAsync(db);
        var deposito = saldi.Conti.Single(c => c.Id == Conto.IdDeposito);

        Assert.Equal(8650m, deposito.Saldo);
        Assert.Equal(-1200m, deposito.Profitto);
        Assert.Equal(new DateOnly(2026, 12, 1), deposito.DataProfitto);
        Assert.Equal(7450m, deposito.Valore);
        Assert.Equal(7450m, saldi.Patrimonio);
        Assert.Equal(8650m, saldi.PatrimonioVersato);
        Assert.Equal(2, db.ProfittiDeposito.Count());
    }

    /// <summary>
    /// Verifica che senza profitto valore e patrimonio coincidano con il versato.
    /// </summary>
    [Fact]
    public async Task SenzaProfitto_ValoreUgualeAlVersato()
    {
        await using var db = await DbConVersatoAsync(1000m);

        var deposito = (await SaldiAsync(db)).Conti.Single(c => c.Id == Conto.IdDeposito);

        Assert.Null(deposito.Profitto);
        Assert.Equal(1000m, deposito.Valore);
    }

    /// <summary>
    /// Verifica che la perdita non possa superare il versato
    /// e che il profitto si possa inserire solo per un deposito.
    /// </summary>
    [Fact]
    public async Task Validator_PerditaOltreIlVersatoOContoSbagliato()
    {
        await using var db = await DbConVersatoAsync(1000m);
        ImpostaProfittoValidator validator = new(db, new CalcoloSaldi(db));

        Assert.True((await validator.ValidateAsync(new ImpostaProfittoCommand(-1000m, new DateOnly(2026, 11, 1)))).IsValid);

        var troppo = await validator.ValidateAsync(new ImpostaProfittoCommand(-1000.01m, new DateOnly(2026, 11, 1)));
        Assert.Contains(troppo.Errors, e => e.ErrorMessage == "La perdita non può superare il capitale versato.");

        var liquidita = await validator.ValidateAsync(new ImpostaProfittoCommand(10m, new DateOnly(2026, 11, 1), Conto.IdPrincipale));
        Assert.Contains(liquidita.Errors, e => e.ErrorMessage == "Il profitto si può inserire solo per un deposito di investimento.");
    }
}
