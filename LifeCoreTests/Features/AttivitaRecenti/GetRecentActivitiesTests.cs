using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.AttivitaRecenti.Queries;
using LifeCoreTests.Features.Movimenti;

namespace LifeCoreTests.Features.AttivitaRecenti;

public class GetRecentActivitiesTests
{
    private static Log LogCompletato(string richiesta, DateTime quando, string messaggio = "Completata elaborazione") => new()
    {
        Richiesta = richiesta,
        Message = $"{messaggio} {richiesta} in 3 ms",
        TimeStamp = quando,
        Level = "Information"
    };

    /// <summary>
    /// Verifica che ogni comando di fatture e candidature venga tradotto
    /// nel tipo e nel titolo giusti.
    /// </summary>
    [Theory]
    [InlineData("CreaFatturaCommand", "Fattura", "Fattura creata")]
    [InlineData("ModificaFatturaCommand", "Fattura", "Fattura modificata")]
    [InlineData("EliminaFatturaCommand", "Fattura", "Fattura eliminata")]
    [InlineData("PagaFatturaCommand", "Fattura", "Fattura pagata")]
    [InlineData("CreateCandidaturaCommand", "Candidatura", "Candidatura creata")]
    [InlineData("UpdateCandidaturaCommand", "Candidatura", "Candidatura modificata")]
    [InlineData("DeleteCandidaturaCommand", "Candidatura", "Candidatura eliminata")]
    public async Task Handle_TraduceIComandi(string richiesta, string tipo, string titolo)
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Logs.Add(LogCompletato(richiesta, new DateTime(2026, 10, 21, 10, 0, 0)));
        await db.SaveChangesAsync();

        var attivita = Assert.Single(await new GetRecentActivitiesHandler(db)
            .Handle(new GetRecentActivitiesQuery(), CancellationToken.None));

        Assert.Equal(tipo, attivita.Tipo);
        Assert.Equal(titolo, attivita.Titolo);
    }

    /// <summary>
    /// Verifica che vengano esclusi i log di avvio, quelli senza messaggio
    /// e quelli di comandi che non sono attività.
    /// </summary>
    [Fact]
    public async Task Handle_IgnoraLogNonRilevanti()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Logs.AddRange(
            LogCompletato("CreaFatturaCommand", new DateTime(2026, 10, 21), "Inizio elaborazione"),
            LogCompletato("LoginCommand", new DateTime(2026, 10, 21)),
            new Log { Richiesta = "CreaFatturaCommand", Message = null, TimeStamp = new DateTime(2026, 10, 21) });
        await db.SaveChangesAsync();

        Assert.Empty(await new GetRecentActivitiesHandler(db)
            .Handle(new GetRecentActivitiesQuery(), CancellationToken.None));
    }

    /// <summary>
    /// Verifica che le esecuzioni dei job compaiano come completate o fallite,
    /// che tutto sia ordinato dal più recente e che il limite venga rispettato (1-50).
    /// </summary>
    [Fact]
    public async Task Handle_UnisceJobOrdinaELimita()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.BackgroundJobs.Add(new BackgroundJob
        {
            Id = "ricorrenze",
            Name = "Ricorrenze",
            Description = "Ricorrenze",
            Interval = TimeSpan.FromHours(1)
        });

        db.BackgroundJobExecutions.AddRange(
            new BackgroundJobExecution
            {
                JobId = "ricorrenze",
                StartedAt = new DateTimeOffset(2026, 10, 21, 9, 0, 0, TimeSpan.Zero),
                CompletedAt = new DateTimeOffset(2026, 10, 21, 9, 0, 1, TimeSpan.Zero),
                Success = true
            },
            new BackgroundJobExecution
            {
                JobId = "ricorrenze",
                StartedAt = new DateTimeOffset(2026, 10, 21, 11, 0, 0, TimeSpan.Zero),
                CompletedAt = new DateTimeOffset(2026, 10, 21, 11, 0, 1, TimeSpan.Zero),
                Success = false
            },
            new BackgroundJobExecution
            {
                // Ancora in corso: non è un'attività conclusa.
                JobId = "ricorrenze",
                StartedAt = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero)
            });

        db.Logs.Add(LogCompletato("PagaFatturaCommand", new DateTime(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc)));
        await db.SaveChangesAsync();

        GetRecentActivitiesHandler handler = new(db);

        var tutte = await handler.Handle(new GetRecentActivitiesQuery(), CancellationToken.None);
        Assert.Equal(["Ricorrenze fallito", "Fattura pagata", "Ricorrenze completato"], tutte.Select(a => a.Titolo));

        Assert.Single(await handler.Handle(new GetRecentActivitiesQuery(0), CancellationToken.None));
        Assert.Equal(2, (await handler.Handle(new GetRecentActivitiesQuery(2), CancellationToken.None)).Count);
    }
}
