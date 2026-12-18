using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Logs.Queries;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.Logs.Queries;

public class GetLogsQueryTests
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
    public async Task Handle_NessunLog_RestituisceListaVuota()
    {
        await using AppDbContext db = CreateDbContext();

        GetLogsHandler handler = new(db);

        List<LogDto> result =
            await handler.Handle(new GetLogsQuery(), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_LogPresenti_RestituisceTuttiICampi()
    {
        await using AppDbContext db = CreateDbContext();

        Log log = new()
        {
            Id = 1,
            Message = "Errore durante il salvataggio.",
            MessageTemplate = "Errore durante il salvataggio.",
            Level = "Error",
            TimeStamp = new DateTime(2026, 10, 1, 10, 30, 0),
            Exception = "System.Exception",
            LogEvent = "{\"Level\":\"Error\"}",
            Richiesta = "CreaFatturaLuce",
            DurataMs = 125
        };

        db.Logs.Add(log);
        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        List<LogDto> result =
            await handler.Handle(new GetLogsQuery(), CancellationToken.None);

        LogDto dto = Assert.Single(result);

        Assert.Equal(log.Id, dto.Id);
        Assert.Equal(log.Message, dto.Message);
        Assert.Equal(log.MessageTemplate, dto.MessageTemplate);
        Assert.Equal(log.Level, dto.Level);
        Assert.Equal(log.TimeStamp, dto.TimeStamp);
        Assert.Equal(log.Exception, dto.Exception);
        Assert.Equal(log.LogEvent, dto.LogEvent);
        Assert.Equal(log.Richiesta, dto.Richiesta);
        Assert.Equal(log.DurataMs, dto.DurataMs);
    }

    [Fact]
    public async Task Handle_FiltroMessage_RestituisceSoloLogCorrispondenti()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = "Errore durante il salvataggio.",
                Level = "Error",
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                Message = "Fattura creata correttamente.",
                Level = "Information",
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(Message: "salvataggio");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        LogDto dto = Assert.Single(result);

        Assert.Equal(1, dto.Id);
    }

    [Fact]
    public async Task Handle_FiltroMessage_LogConMessageNull_NonVieneRestituito()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = null,
                Level = "Error",
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                Message = "Errore durante il salvataggio.",
                Level = "Error",
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(Message: "Errore");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        LogDto dto = Assert.Single(result);

        Assert.Equal(2, dto.Id);
    }

    [Fact]
    public async Task Handle_FiltroLevel_RestituisceSoloLogDelLivelloRichiesto()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = "Informazione",
                Level = "Information",
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                Message = "Errore",
                Level = "Error",
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            },
            new Log
            {
                Id = 3,
                Message = "Altro errore",
                Level = "Error",
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(Level: "Error");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.All(result, log => Assert.Equal("Error", log.Level));
    }

    [Fact]
    public async Task Handle_DurataAsc_OrdinaPerDurataCrescente()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                Message = "Log 1",
                DurataMs = 300,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                Message = "Log 2",
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            },
            new Log
            {
                Id = 3,
                Message = "Log 3",
                DurataMs = 200,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(DurataMsOrder: "asc");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal([2, 3, 1], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_DurataDesc_OrdinaPerDurataDecrescente()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                DurataMs = 300,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            },
            new Log
            {
                Id = 3,
                DurataMs = 200,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(DurataMsOrder: "desc");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal([1, 3, 2], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_DurataUguale_OrdinaPerTimestampDecrescente()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            },
            new Log
            {
                Id = 3,
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(DurataMsOrder: "asc");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal([2, 3, 1], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_TimestampAsc_OrdinaPerTimestampCrescente()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            },
            new Log
            {
                Id = 2,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 3,
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(TimestampOrder: "asc");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal([2, 3, 1], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_SenzaOrdinamento_OrdinaPerTimestampDecrescente()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            },
            new Log
            {
                Id = 3,
                TimeStamp = new DateTime(2026, 10, 1, 11, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        List<LogDto> result =
            await handler.Handle(
                new GetLogsQuery(),
                CancellationToken.None);

        Assert.Equal([2, 3, 1], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_DurataOrderHaPrioritaSuTimestampOrder()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.AddRange(
            new Log
            {
                Id = 1,
                DurataMs = 300,
                TimeStamp = new DateTime(2026, 10, 1, 10, 0, 0)
            },
            new Log
            {
                Id = 2,
                DurataMs = 100,
                TimeStamp = new DateTime(2026, 10, 1, 12, 0, 0)
            });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        GetLogsQuery query = new(
            TimestampOrder: "asc",
            DurataMsOrder: "desc");

        List<LogDto> result =
            await handler.Handle(query, CancellationToken.None);

        Assert.Equal([1, 2], result.Select(x => x.Id));
    }

    [Fact]
    public async Task Handle_CancellationTokenAnnullato_LanciaOperationCanceledException()
    {
        await using AppDbContext db = CreateDbContext();

        db.Logs.Add(new Log
        {
            Id = 1,
            Message = "Test",
            TimeStamp = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        GetLogsHandler handler = new(db);

        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.Handle(new GetLogsQuery(), cts.Token));
    }
}