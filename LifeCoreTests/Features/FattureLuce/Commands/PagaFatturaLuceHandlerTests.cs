using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace LifeCoreTests.Features.FattureLuce.Commands;

public class PagaFatturaLuceHandlerTests
{
    private static AppDbContext CreateDbContext()
    {
        DbContextOptions<AppDbContext> options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new AppDbContext(options);
    }
    /// <summary>
/// Verifica che una fattura non pagata venga segnata come pagata.
/// </summary>
[Fact]
public async Task Handle_FatturaNonPagata_SegnaComePagata()
{
    await using AppDbContext db = CreateDbContext();

    Fattura fattura = new()
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = false,
        Note = "Nota",
        MeseRiferimento = "2026/10",
        Tipo = TipoFattura.Altro
    };

    db.Fatture.Add(fattura);
    await db.SaveChangesAsync();

    PagaFatturaLuceHandler handler = new(db, TimeProvider.System);

    PagaFatturaEsito result = await handler.Handle(
        new PagaFatturaCommand(1),
        CancellationToken.None);

    Assert.Equal(PagaFatturaEsito.Pagata, result);

    Fattura? aggiornata = await db.Fatture.FindAsync(1);

    Assert.NotNull(aggiornata);
    Assert.True(aggiornata.Pagata);
}

/// <summary>
/// Verifica che il pagamento di una fattura inesistente
/// restituisca l'esito NonTrovata.
/// </summary>
[Fact]
public async Task Handle_FatturaNonEsistente_RestituisceNonTrovata()
{
    await using AppDbContext db = CreateDbContext();

    PagaFatturaLuceHandler handler = new(db, TimeProvider.System);

    PagaFatturaEsito result = await handler.Handle(
        new PagaFatturaCommand(999),
        CancellationToken.None);

    Assert.Equal(PagaFatturaEsito.NonTrovata, result);
}

/// <summary>
/// Verifica che una fattura già pagata non venga modificata
/// e restituisca l'esito GiaPagata.
/// </summary>
[Fact]
public async Task Handle_FatturaGiaPagata_RestituisceGiaPagata()
{
    await using AppDbContext db = CreateDbContext();

    Fattura fattura = new()
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = true,
        Note = "Nota",
        MeseRiferimento = "2026/10",
        Tipo = TipoFattura.Internet
    };

    db.Fatture.Add(fattura);
    await db.SaveChangesAsync();

    PagaFatturaLuceHandler handler = new(db, TimeProvider.System);

    PagaFatturaEsito result = await handler.Handle(
        new PagaFatturaCommand(1),
        CancellationToken.None);

    Assert.Equal(PagaFatturaEsito.GiaPagata, result);

    Fattura? aggiornata = await db.Fatture.FindAsync(1);

    Assert.NotNull(aggiornata);
    Assert.True(aggiornata.Pagata);
}

/// <summary>
/// Verifica che l'operazione venga annullata quando
/// il token di cancellazione è già stato annullato.
/// </summary>
[Fact]
public async Task Handle_TokenAnnullato_LanciaOperationCanceledException()
{
    await using AppDbContext db = CreateDbContext();

    PagaFatturaLuceHandler handler = new(db, TimeProvider.System);

    using CancellationTokenSource cts = new();
    cts.Cancel();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => handler.Handle(
            new PagaFatturaCommand(1),
            cts.Token));
}

/// <summary>
/// Verifica che il pagamento registri un'uscita collegata alla fattura,
/// con l'importo della fattura e la data del pagamento.
/// </summary>
[Fact]
public async Task Handle_FatturaNonPagata_CreaMovimentoDiUscita()
{
    await using AppDbContext db = CreateDbContext();

    db.Fatture.Add(new Fattura
    {
        Id = 1,
        Importo = 84.30m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        MeseRiferimento = "2026/10",
        Tipo = TipoFattura.Luce
    });
    await db.SaveChangesAsync();

    FakeTimeProvider timeProvider = new(new DateTimeOffset(2026, 10, 15, 10, 0, 0, TimeSpan.Zero));
    timeProvider.SetLocalTimeZone(TimeZoneInfo.Utc);

    PagaFatturaLuceHandler handler = new(db, timeProvider);

    await handler.Handle(new PagaFatturaCommand(1), CancellationToken.None);

    Movimento movimento = Assert.Single(db.Movimenti);
    Assert.Equal(TipoMovimento.Uscita, movimento.Tipo);
    Assert.Equal(OrigineMovimento.Fattura, movimento.Origine);
    Assert.Equal(1, movimento.FatturaId);
    Assert.Equal(84.30m, movimento.Importo);
    Assert.Equal(Categoria.IdBollette, movimento.CategoriaId);
    Assert.Equal(new DateOnly(2026, 10, 15), movimento.Data);
    Assert.Equal("Fattura Luce 2026/10", movimento.Descrizione);
}

/// <summary>
/// Verifica che una fattura che ha già un movimento collegato
/// (rimessa da pagare e poi ripagata) non generi un secondo movimento.
/// </summary>
[Fact]
public async Task Handle_FatturaConMovimentoEsistente_NonDuplicaMovimento()
{
    await using AppDbContext db = CreateDbContext();

    db.Fatture.Add(new Fattura
    {
        Id = 1,
        Importo = 50m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        MeseRiferimento = "2026/10",
        Tipo = TipoFattura.Gas
    });

    db.Movimenti.Add(new Movimento
    {
        Tipo = TipoMovimento.Uscita,
        Data = new DateOnly(2026, 10, 5),
        Importo = 50m,
        Descrizione = "Fattura Gas 2026/10",
        CategoriaId = Categoria.IdBollette,
        Origine = OrigineMovimento.Fattura,
        FatturaId = 1
    });
    await db.SaveChangesAsync();

    PagaFatturaLuceHandler handler = new(db, TimeProvider.System);

    PagaFatturaEsito result = await handler.Handle(
        new PagaFatturaCommand(1),
        CancellationToken.None);

    Assert.Equal(PagaFatturaEsito.Pagata, result);
    Assert.Single(db.Movimenti);
}
}