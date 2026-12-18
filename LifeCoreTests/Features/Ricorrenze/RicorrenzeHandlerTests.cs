using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Commands;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Ricorrenze.Queries;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Features.Ricorrenze.Validators;
using LifeCoreTests.Features.Movimenti;

namespace LifeCoreTests.Features.Ricorrenze;

public class RicorrenzeHandlerTests
{
    private static CreaRicorrenzaCommand NuovaRata() => new(
        "Rata lavatrice",
        TipoMovimento.Uscita,
        49.90m,
        1,
        null,
        FrequenzaRicorrenza.Mensile,
        new DateOnly(2026, 10, 15),
        10,
        null,
        true);

    /// <summary>
    /// Verifica che alla creazione le scadenze già arrivate vengano subito registrate.
    /// </summary>
    [Fact]
    public async Task Crea_GeneraSubitoLeScadenzeArrivate()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var timeProvider = RicorrenzeServiceTests.Oggi(2026, 10, 21);

        await new CreaRicorrenzaHandler(db, new RicorrenzeService(db, timeProvider))
            .Handle(NuovaRata(), CancellationToken.None);

        Movimento movimento = Assert.Single(db.Movimenti);
        Assert.Equal(new DateOnly(2026, 10, 15), movimento.Data);
    }

    /// <summary>
    /// Verifica che la modifica valga solo per le scadenze future
    /// e che allungare una ricorrenza conclusa la riattivi.
    /// </summary>
    [Fact]
    public async Task Modifica_ValeSoloPerIlFuturoERiattiva()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza ricorrenza = RicorrenzeServiceTests.Rata(numero: 2);
        db.Ricorrenze.Add(ricorrenza);
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 8, 20)).GeneraAsync(CancellationToken.None);
        Assert.False(ricorrenza.Attiva);

        var timeProvider = RicorrenzeServiceTests.Oggi(2026, 9, 20);

        bool trovata = await new ModificaRicorrenzaHandler(db, new RicorrenzeService(db, timeProvider))
            .Handle(
                new ModificaRicorrenzaCommand(ricorrenza.Id, "Rata lavatrice", 60m, 1, null, 3, null, true),
                CancellationToken.None);

        Assert.True(trovata);
        Assert.Equal([49.90m, 49.90m, 60m], db.Movimenti.OrderBy(m => m.Data).Select(m => m.Importo));
        Assert.False(ricorrenza.Attiva);
    }

    /// <summary>
    /// Verifica che eliminando la ricorrenza i movimenti registrati restino.
    /// </summary>
    [Fact]
    public async Task Elimina_MovimentiRegistratiRestano()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza ricorrenza = RicorrenzeServiceTests.Rata();
        db.Ricorrenze.Add(ricorrenza);
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 8, 20)).GeneraAsync(CancellationToken.None);

        bool eliminata = await new EliminaRicorrenzaHandler(db)
            .Handle(new EliminaRicorrenzaCommand(ricorrenza.Id), CancellationToken.None);

        Assert.True(eliminata);
        Assert.Empty(db.Ricorrenze);
        Assert.Equal(2, db.Movimenti.Count());
    }

    /// <summary>
    /// Verifica che la conferma registri il movimento con l'importo corretto
    /// e che il salto elimini la proposta senza registrare nulla.
    /// </summary>
    [Fact]
    public async Task ConfermaESalta_GestisconoLeProposte()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Ricorrenze.Add(RicorrenzeServiceTests.Rata(automatica: false));
        await db.SaveChangesAsync();

        await new RicorrenzeService(db, RicorrenzeServiceTests.Oggi(2026, 8, 20)).GeneraAsync(CancellationToken.None);

        var proposte = db.MovimentiDaConfermare.OrderBy(p => p.Data).ToList();

        await new ConfermaMovimentoHandler(db)
            .Handle(new ConfermaMovimentoCommand(proposte[0].Id, 52.10m, null), CancellationToken.None);

        await new SaltaMovimentoHandler(db)
            .Handle(new SaltaMovimentoCommand(proposte[1].Id), CancellationToken.None);

        Movimento movimento = Assert.Single(db.Movimenti);
        Assert.Equal(52.10m, movimento.Importo);
        Assert.Equal(new DateOnly(2026, 7, 15), movimento.Data);
        Assert.Equal(1, movimento.Occorrenza);
        Assert.Empty(db.MovimentiDaConfermare);
    }

    /// <summary>
    /// Verifica che l'elenco riporti la prossima scadenza delle ricorrenze attive.
    /// </summary>
    [Fact]
    public async Task GetRicorrenze_RiportaProssimaScadenza()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Ricorrenza ricorrenza = RicorrenzeServiceTests.Rata();
        ricorrenza.OccorrenzeGenerate = 3;
        db.Ricorrenze.Add(ricorrenza);
        await db.SaveChangesAsync();

        var elenco = await new GetRicorrenzeHandler(db)
            .Handle(new GetRicorrenzeQuery(), CancellationToken.None);

        RicorrenzaDto dto = Assert.Single(elenco);
        Assert.Equal(new DateOnly(2026, 10, 15), dto.ProssimaData);
        Assert.Equal("Casa", dto.Categoria);
    }

    /// <summary>
    /// Verifica le regole principali della validazione.
    /// </summary>
    [Fact]
    public async Task Validatori_RifiutanoDatiNonValidi()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Assert.True((await new CreaRicorrenzaValidator(db).ValidateAsync(NuovaRata())).IsValid);

        var entrambiIFini = await new CreaRicorrenzaValidator(db)
            .ValidateAsync(NuovaRata() with { DataFine = new DateOnly(2027, 1, 1) });
        Assert.Contains(entrambiIFini.Errors, e => e.ErrorMessage.Contains("non entrambi"));

        var categoriaSbagliata = await new CreaRicorrenzaValidator(db)
            .ValidateAsync(NuovaRata() with { CategoriaId = MovimentiTestDb.IdStipendio });
        Assert.Contains(categoriaSbagliata.Errors, e => e.PropertyName == nameof(CreaRicorrenzaCommand.CategoriaId));

        Ricorrenza esistente = RicorrenzeServiceTests.Rata();
        esistente.OccorrenzeGenerate = 5;
        db.Ricorrenze.Add(esistente);
        await db.SaveChangesAsync();

        var troppoPoche = await new ModificaRicorrenzaValidator(db).ValidateAsync(
            new ModificaRicorrenzaCommand(esistente.Id, "Rata", 10m, 1, null, 4, null, true));
        Assert.Contains(troppoPoche.Errors, e => e.PropertyName == nameof(ModificaRicorrenzaCommand.NumeroOccorrenze));
    }
}
