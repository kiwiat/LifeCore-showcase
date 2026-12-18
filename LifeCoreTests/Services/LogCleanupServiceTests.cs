using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace LifeCoreTests.Services;

/// <summary>
/// Testa la logica di pulizia dei log applicativi.
/// </summary>
public class LogCleanupServiceTests
{
    
    private static AppDbContext CreateDbContext()
    {
        DbContextOptions<AppDbContext> options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task PulisciLogAsync_EliminaSoloILogPiuVecchiDiSetteGiorni()
    {
        await using AppDbContext db = CreateDbContext();

        DateTime now = new(2026, 10, 3, 12, 0, 0);

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = "Vecchio",
                TimeStamp = now.AddDays(-8)
            },
            new Log
            {
                Id = 2,
                Message = "Limite",
                TimeStamp = now.AddDays(-7)
            },
            new Log
            {
                Id = 3,
                Message = "Recente",
                TimeStamp = now.AddDays(-1)
            });

        await db.SaveChangesAsync();

        Mock<ILogger<LogCleanupService>> loggerMock = new();

        TimeProvider timeProvider =
            new FakeTimeProvider(now);

        LogCleanupService service =
            new(db, loggerMock.Object, timeProvider);

        await service.PulisciLogAsync(CancellationToken.None);

        List<Log> logs = await db.Logs
            .OrderBy(l => l.Id)
            .ToListAsync();

        Assert.Equal(2, logs.Count);
        Assert.Equal([2, 3], logs.Select(l => l.Id));
    }

    [Fact]
    public async Task PulisciLogAsync_NessunLogDaEliminare_NonEliminaNulla()
    {
        await using AppDbContext db = CreateDbContext();

        DateTime now = new(2026, 10, 3, 12, 0, 0);

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = "Recente",
                TimeStamp = now.AddDays(-1)
            },
            new Log
            {
                Id = 2,
                Message = "Limite",
                TimeStamp = now.AddDays(-7)
            });

        await db.SaveChangesAsync();

        Mock<ILogger<LogCleanupService>> loggerMock = new();

        TimeProvider timeProvider =
            new FakeTimeProvider(now);

        LogCleanupService service =
            new(db, loggerMock.Object, timeProvider);

        await service.PulisciLogAsync(CancellationToken.None);

        Assert.Equal(2, await db.Logs.CountAsync());
    }

    [Fact]
    public async Task PulisciLogAsync_ScriveLogInformativo()
    {
        await using AppDbContext db = CreateDbContext();

        DateTime now = new(2026, 10, 3, 12, 0, 0);

        db.Logs.Add(new Log
        {
            Id = 1,
            Message = "Vecchio",
            TimeStamp = now.AddDays(-8)
        });

        await db.SaveChangesAsync();

        Mock<ILogger<LogCleanupService>> loggerMock = new();

        TimeProvider timeProvider =
            new FakeTimeProvider(now);

        LogCleanupService service =
            new(db, loggerMock.Object, timeProvider);

        await service.PulisciLogAsync(CancellationToken.None);

        loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>(
                    (state, _) =>
                        state!.ToString()!.Contains("Pulizia log completata")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
    [Fact]
    public async Task PulisciLogAsync_CancellationTokenAnnullato_LanciaOperationCanceledException()
    {
        await using AppDbContext db = CreateDbContext();

        DateTime now = new(2026, 10, 3, 12, 0, 0);

        db.Logs.Add(new Log
        {
            Id = 1,
            Message = "Vecchio",
            TimeStamp = now.AddDays(-8)
        });

        await db.SaveChangesAsync();

        Mock<ILogger<LogCleanupService>> loggerMock = new();

        TimeProvider timeProvider =
            new FakeTimeProvider(now);

        LogCleanupService service =
            new(db, loggerMock.Object, timeProvider);

        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.PulisciLogAsync(cts.Token));
    }
    
    
    
    
    
    
    #region PulisciLogAsync

    /// <summary>
    /// Verifica che un log esattamente al limite dei sette giorni venga mantenuto.
    /// </summary>
    [Fact]
    public async Task PulisciLogAsync_MantieneLogEsattamenteAlLimite()
    {
        // Arrange
        var now = new DateTimeOffset(
            2026,
            10,
            1,
            19,
            0,
            0,
            TimeSpan.FromHours(2));

        var timeProvider = new FakeTimeProvider(now);

        // Fuso fisso: il test non deve dipendere dal fuso del computer (in CI è UTC).
        timeProvider.SetLocalTimeZone(
            TimeZoneInfo.CreateCustomTimeZone("UTC+2", TimeSpan.FromHours(2), "UTC+2", "UTC+2"));

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        // Stesso calcolo del servizio: ora locale del TimeProvider meno sette giorni.
        var limite = timeProvider.GetLocalNow().DateTime.AddDays(-7);

        db.Logs.Add(new Log
        {
            Id = 1,
            Message = "Log al limite",
            TimeStamp = limite
        });

        await db.SaveChangesAsync();

        var loggerMock = new Mock<ILogger<LogCleanupService>>();

        var service = new LogCleanupService(
            db,
            loggerMock.Object,
            timeProvider);

        // Act
        await service.PulisciLogAsync(CancellationToken.None);

        // Assert
        var log = await db.Logs.SingleOrDefaultAsync();

        Assert.NotNull(log);
        Assert.Equal(1, log.Id);
    }

    #endregion
}