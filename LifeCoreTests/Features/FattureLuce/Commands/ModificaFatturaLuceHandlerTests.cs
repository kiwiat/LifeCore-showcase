using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Commands;

public class ModificaFatturaLuceHandlerTests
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
/// Verifica che una fattura esistente venga modificata
/// con tutti i dati ricevuti dal comando.
/// </summary>
[Fact]
public async Task Handle_FatturaEsistente_ModificaTuttiICampiERestituisceTrue()
{
    await using AppDbContext db = CreateDbContext();

    Fattura fattura = new()
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 9, 1),
        DataScadenza = new DateOnly(2026, 9, 30),
        Pagata = false,
        Note = "Nota precedente",
        MeseRiferimento = "2026/09",
        Tipo = TipoFattura.Altro
    };

    db.Fatture.Add(fattura);
    await db.SaveChangesAsync();

    ModificaFatturaLuceHandler handler = new(db);

    ModificaFatturaCommand command = new(
        1,
        250.50m,
        new DateOnly(2026, 10, 1),
        new DateOnly(2026, 10, 31),
        true,
        "Nota aggiornata",
        "2026/10",
        TipoFattura.Altro);

    bool result = await handler.Handle(
        command,
        CancellationToken.None);

    Assert.True(result);

    Fattura? aggiornata = await db.Fatture
        .FindAsync(1);

    Assert.NotNull(aggiornata);
    Assert.Equal(250.50m, aggiornata.Importo);
    Assert.Equal(
        new DateOnly(2026, 10, 1),
        aggiornata.DataEmissione);
    Assert.Equal(
        new DateOnly(2026, 10, 31),
        aggiornata.DataScadenza);
    Assert.True(aggiornata.Pagata);
    Assert.Equal("Nota aggiornata", aggiornata.Note);
    Assert.Equal("2026/10", aggiornata.MeseRiferimento);
}

/// <summary>
/// Verifica che il comando restituisca false quando
/// la fattura da modificare non esiste.
/// </summary>
[Fact]
public async Task Handle_FatturaNonEsistente_RestituisceFalse()
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceHandler handler = new(db);

    ModificaFatturaCommand command = new(
        999,
        250m,
        new DateOnly(2026, 10, 1),
        new DateOnly(2026, 10, 31),
        true,
        "Nota",
        "2026/10",
        TipoFattura.Gas);

    bool result = await handler.Handle(
        command,
        CancellationToken.None);

    Assert.False(result);
}

/// <summary>
/// Verifica che l'operazione venga annullata quando
/// il token di cancellazione è già stato annullato.
/// </summary>
[Fact]
public async Task Handle_TokenAnnullato_LanciaOperationCanceledException()
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceHandler handler = new(db);

    using CancellationTokenSource cts = new();
    cts.Cancel();

    ModificaFatturaCommand command = new(
        1,
        250m,
        new DateOnly(2026, 10, 1),
        new DateOnly(2026, 10, 31),
        true,
        "Nota",
        "2026/10",
        TipoFattura.Altro);

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => handler.Handle(command, cts.Token));
}
}