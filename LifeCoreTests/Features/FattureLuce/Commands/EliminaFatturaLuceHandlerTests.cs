using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Commands;

public class EliminaFatturaLuceHandlerTests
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
    /// Verifica che una fattura esistente venga eliminata correttamente.
    /// </summary>
    [Fact]
    public async Task Handle_FatturaEsistente_EliminaEFRestituisceTrue()
    {
        await using AppDbContext db = CreateDbContext();

        Fattura fattura = new()
        {
            Id = 1,
            Importo = 100m,
            DataEmissione = new DateOnly(2026, 10, 1),
            DataScadenza = new DateOnly(2026, 10, 31),
            Pagata = false,
            MeseRiferimento = "2026/10",
            Tipo = TipoFattura.Altro
        };

        db.Fatture.Add(fattura);
        await db.SaveChangesAsync();

        EliminaFatturaLuceHandler handler = new(db);

        bool result = await handler.Handle(
            new EliminaFatturaCommand(1),
            CancellationToken.None);

        Assert.True(result);
        Assert.Empty(await db.Fatture.ToListAsync());
    }

    /// <summary>
    /// Verifica che il comando restituisca false quando
    /// la fattura richiesta non esiste.
    /// </summary>
    [Fact]
    public async Task Handle_FatturaNonEsistente_RestituisceFalse()
    {
        await using AppDbContext db = CreateDbContext();

        EliminaFatturaLuceHandler handler = new(db);

        bool result = await handler.Handle(
            new EliminaFatturaCommand(999),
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

        EliminaFatturaLuceHandler handler = new(db);

        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.Handle(
                new EliminaFatturaCommand(1),
                cts.Token));
    }
}