using LifeCore.Data;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Commands;

/// <summary>
/// Contiene i test unitari per il command handler di creazione
/// delle fatture della luce.
/// </summary>
public class CreaFatturaLuceHandlerTests
{
    /// <summary>
    /// Verifica che il handler crei e salvi correttamente
    /// una nuova fattura della luce e restituisca l'identificativo generato.
    /// </summary>
    [Fact]
    public async Task Handle_CreaFatturaERestituisceId()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var handler = new CreaFatturaHandler(db);

        var command = new CreaFatturaCommand(
            "2026/01",
            100.50m,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 1, 30),
            false,
            "Prima fattura",
            TipoFattura.Gas);

        // Act
        var id = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(id > 0);

        var fattura = await db.Fatture
            .SingleAsync();

        Assert.Equal(id, fattura.Id);
        Assert.Equal(command.MeseRiferimento, fattura.MeseRiferimento);
        Assert.Equal(command.Importo, fattura.Importo);
        Assert.Equal(command.DataEmissione, fattura.DataEmissione);
        Assert.Equal(command.DataScadenza, fattura.DataScadenza);
        Assert.Equal(command.Pagata, fattura.Pagata);
        Assert.Equal(command.Note, fattura.Note);
    }

    /// <summary>
    /// Verifica che il handler gestisca correttamente una fattura
    /// già pagata senza note.
    /// </summary>
    [Fact]
    public async Task Handle_FatturaPagataSenzaNote_SalvaCorrettamente()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var handler = new CreaFatturaHandler(db);

        var command = new CreaFatturaCommand(
            "2026/02",
            250.75m,
            new DateOnly(2026, 2, 10),
            new DateOnly(2026, 2, 25),
            true,
            null,
            TipoFattura.Altro);

        // Act
        var id = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        var fattura = await db.Fatture
            .SingleAsync();

        Assert.Equal(id, fattura.Id);
        Assert.Equal("2026/02", fattura.MeseRiferimento);
        Assert.Equal(250.75m, fattura.Importo);
        Assert.Equal(new DateOnly(2026, 2, 10), fattura.DataEmissione);
        Assert.Equal(new DateOnly(2026, 2, 25), fattura.DataScadenza);
        Assert.True(fattura.Pagata);
        Assert.Null(fattura.Note);
    }
}