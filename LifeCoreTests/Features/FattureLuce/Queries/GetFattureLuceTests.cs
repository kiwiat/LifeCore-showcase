using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Fatture.Queries;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Queries;

public class GetFattureLuceTests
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
/// Verifica che il recupero restituisca una lista vuota
/// quando non sono presenti fatture.
/// </summary>
[Fact]
public async Task Handle_NessunaFattura_RestituisceListaVuota()
{
    await using AppDbContext db = CreateDbContext();

    GetFattureHandler handler = new(db);

    List<FatturaDto> result = await handler.Handle(
        new GetFattureQuery(),
        CancellationToken.None);

    Assert.Empty(result);
}

/// <summary>
/// Verifica che le fatture vengano recuperate correttamente,
/// mappate nei DTO e ordinate dalla più recente alla più vecchia.
/// </summary>
[Fact]
public async Task Handle_FatturePresenti_RestituisceDtoOrdinatiPerData()
{
    await using AppDbContext db = CreateDbContext();

    Fattura fatturaVecchia = new()
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 8, 1),
        DataScadenza = new DateOnly(2026, 8, 31),
        Pagata = false,
        Note = "Fattura vecchia",
        MeseRiferimento = "2026/08"
    };

    Fattura fatturaRecente = new()
    {
        Id = 2,
        Importo = 250.50m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = true,
        Note = "Fattura recente",
        MeseRiferimento = "2026/10"
    };

    db.Fatture.AddRange(fatturaVecchia, fatturaRecente);
    await db.SaveChangesAsync();

    GetFattureHandler handler = new(db);

    List<FatturaDto> result = await handler.Handle(
        new GetFattureQuery(),
        CancellationToken.None);

    Assert.Equal(2, result.Count);

    Assert.Equal(2, result[0].Id);
    Assert.Equal(250.50m, result[0].Importo);
    Assert.Equal(new DateOnly(2026, 10, 1), result[0].DataEmissione);
    Assert.Equal(new DateOnly(2026, 10, 31), result[0].DataScadenza);
    Assert.True(result[0].Pagata);
    Assert.Equal("Fattura recente", result[0].Note);
    Assert.Equal("2026/10", result[0].MeseRiferimento);

    Assert.Equal(1, result[1].Id);
    Assert.Equal(100m, result[1].Importo);
    Assert.Equal(new DateOnly(2026, 8, 1), result[1].DataEmissione);
    Assert.Equal(new DateOnly(2026, 8, 31), result[1].DataScadenza);
    Assert.False(result[1].Pagata);
    Assert.Equal("Fattura vecchia", result[1].Note);
    Assert.Equal("2026/08", result[1].MeseRiferimento);
}

/// <summary>
/// Verifica che il token di cancellazione venga rispettato
/// durante il recupero delle fatture.
/// </summary>
[Fact]
public async Task Handle_TokenAnnullato_LanciaOperationCanceledException()
{
    await using AppDbContext db = CreateDbContext();

    GetFattureHandler handler = new(db);

    using CancellationTokenSource cts = new();
    cts.Cancel();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => handler.Handle(
            new GetFattureQuery(),
            cts.Token));
}
}