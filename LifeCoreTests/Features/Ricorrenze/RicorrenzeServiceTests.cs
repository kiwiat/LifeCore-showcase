using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Ricorrenze.Services;
using LifeCoreTests.Features.Movimenti;
using Microsoft.Extensions.Time.Testing;

namespace LifeCoreTests.Features.Ricorrenze;

public class RicorrenzeServiceTests
{
    /// <summary>
    /// Orologio fermo al giorno indicato, a mezzogiorno UTC.
    /// </summary>
    internal static FakeTimeProvider Oggi(int anno, int mese, int giorno)
    {
        FakeTimeProvider timeProvider = new(new DateTimeOffset(anno, mese, giorno, 12, 0, 0, TimeSpan.Zero));
        timeProvider.SetLocalTimeZone(TimeZoneInfo.Utc);
        return timeProvider;
    }

    internal static Ricorrenza Rata(bool automatica = true, int? numero = 10) => new()
    {
        Descrizione = "Rata lavatrice",
        Tipo = TipoMovimento.Uscita,
        Importo = 49.90m,
        CategoriaId = 1,
        Frequenza = FrequenzaRicorrenza.Mensile,
        DataInizio = new DateOnly(2026, 7, 15),
        NumeroOccorrenze = numero,
        Automatica = automatica
    };

    /// <summary>
    /// Verifica che una scadenza del 31 cada a fine mese nei mesi corti
    /// e torni al 31 nei mesi lunghi.
    /// </summary>
    [Fact]
    public void DataOccorrenza_Giorno31_UsaUltimoGiornoDelMese()
    {
        Ricorrenza ricorrenza = new()
        {
            Frequenza = FrequenzaRicorrenza.Mensile,
            DataInizio = new DateOnly(2027, 1, 31)
        };

        Assert.Equal(new DateOnly(2027, 2, 28), ricorrenza.DataOccorrenza(1));
        Assert.Equal(new DateOnly(2027, 3, 31), ricorrenza.DataOccorrenza(2));
        Assert.Equal(new DateOnly(2027, 4, 30), ricorrenza.DataOccorrenza(3));
    }

    /// <summary>
    /// Verifica che la frequenza annuale mantenga giorno e mese.
    /// </summary>
    [Fact]
    public void DataOccorrenza_Annuale_StessoGiornoOgniAnno()
    {
        Ricorrenza ricorrenza = new()
        {
            Frequenza = FrequenzaRicorrenza.Annuale,
            DataInizio = new DateOnly(2026, 3, 10)
        };

        Assert.Equal(new DateOnly(2028, 3, 10), ricorrenza.DataOccorrenza(2));
    }

    /// <summary>
    /// Verifica il recupero: dopo mesi senza esecuzioni vengono registrate
    /// tutte le scadenze arretrate, ognuna con la sua data e il suo numero di rata.
    /// </summary>
    [Fact]
    public async Task Genera_RecuperaScadenzeArretrateConLaLoroData()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata());
        await db.SaveChangesAsync();

        var esito = await new RicorrenzeService(db, Oggi(2026, 10, 21)).GeneraAsync(CancellationToken.None);

        Assert.Equal(4, esito.MovimentiRegistrati);

        var movimenti = db.Movimenti.OrderBy(m => m.Data).ToList();

        Assert.Equal(
            [new DateOnly(2026, 7, 15), new DateOnly(2026, 8, 15), new DateOnly(2026, 9, 15), new DateOnly(2026, 10, 15)],
            movimenti.Select(m => m.Data));
        Assert.Equal("Rata lavatrice (4/10)", movimenti[^1].Descrizione);
        Assert.All(movimenti, m => Assert.Equal(OrigineMovimento.Ricorrenza, m.Origine));
        Assert.Equal(4, db.Ricorrenze.Single().OccorrenzeGenerate);
    }

    /// <summary>
    /// Verifica che eseguire il job più volte non crei doppioni.
    /// </summary>
    [Fact]
    public async Task Genera_EseguitoDueVolte_NonCreaDoppioni()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata());
        await db.SaveChangesAsync();

        RicorrenzeService service = new(db, Oggi(2026, 10, 21));

        await service.GeneraAsync(CancellationToken.None);
        var seconda = await service.GeneraAsync(CancellationToken.None);

        Assert.Equal(0, seconda.MovimentiRegistrati);
        Assert.Equal(4, db.Movimenti.Count());
    }

    /// <summary>
    /// Verifica che un movimento generato e poi eliminato non venga ricreato.
    /// </summary>
    [Fact]
    public async Task Genera_MovimentoEliminato_NonVieneRicreato()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata());
        await db.SaveChangesAsync();

        RicorrenzeService service = new(db, Oggi(2026, 7, 20));

        await service.GeneraAsync(CancellationToken.None);
        db.Movimenti.Remove(db.Movimenti.Single());
        await db.SaveChangesAsync();

        await service.GeneraAsync(CancellationToken.None);

        Assert.Empty(db.Movimenti);
    }

    /// <summary>
    /// Verifica che dopo l'ultima rata la ricorrenza si chiuda.
    /// </summary>
    [Fact]
    public async Task Genera_UltimaRata_ConcludeRicorrenza()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata(numero: 3));
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, Oggi(2027, 6, 1)).GeneraAsync(CancellationToken.None);

        Ricorrenza ricorrenza = db.Ricorrenze.Single();

        Assert.Equal(3, db.Movimenti.Count());
        Assert.False(ricorrenza.Attiva);
        Assert.Null(ricorrenza.ProssimaData());
    }

    /// <summary>
    /// Verifica che la data di fine venga rispettata e che le ricorrenze
    /// senza fine non abbiano il contatore nella descrizione.
    /// </summary>
    [Fact]
    public async Task Genera_DataFine_FermaLaRicorrenza()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza ricorrenza = Rata(numero: null);
        ricorrenza.DataFine = new DateOnly(2026, 8, 31);
        db.Ricorrenze.Add(ricorrenza);
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, Oggi(2026, 10, 21)).GeneraAsync(CancellationToken.None);

        Assert.Equal(2, db.Movimenti.Count());
        Assert.All(db.Movimenti, m => Assert.Equal("Rata lavatrice", m.Descrizione));
        Assert.False(ricorrenza.Attiva);
    }

    /// <summary>
    /// Verifica che le ricorrenze da confermare creino proposte e non movimenti.
    /// </summary>
    [Fact]
    public async Task Genera_DaConfermare_CreaProposte()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata(automatica: false));
        await db.SaveChangesAsync();

        var esito = await new RicorrenzeService(db, Oggi(2026, 8, 20)).GeneraAsync(CancellationToken.None);

        Assert.Equal(2, esito.DaConfermare);
        Assert.Empty(db.Movimenti);
        Assert.Equal(2, db.MovimentiDaConfermare.Count());
    }

    /// <summary>
    /// Verifica che una ricorrenza che parte nel futuro non generi nulla.
    /// </summary>
    [Fact]
    public async Task Genera_PrimaScadenzaFutura_NonGeneraNulla()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(Rata());
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, Oggi(2026, 7, 14)).GeneraAsync(CancellationToken.None);

        Assert.Empty(db.Movimenti);
        Assert.True(db.Ricorrenze.Single().Attiva);
    }
}
