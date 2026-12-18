using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Candidature.Commands;
using LifeCore.Features.Candidature.Queries;
using LifeCore.Features.Candidature.Validators;
using LifeCoreTests.Features.Movimenti;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace LifeCoreTests.Features.Candidature;

public class CandidatureTests
{
    private static readonly FakeTimeProvider Orologio = Ora();

    private static FakeTimeProvider Ora()
    {
        FakeTimeProvider ora = new(new DateTimeOffset(2026, 12, 7, 18, 30, 0, TimeSpan.Zero));
        ora.SetLocalTimeZone(TimeZoneInfo.Utc);
        return ora;
    }

    private static Candidatura Candidatura(string azienda, DateOnly data, StatoCandidatura stato = StatoCandidatura.Inviata, string portale = "LinkedIn") => new()
    {
        Azienda = azienda,
        Ruolo = "Sviluppatore .NET",
        Portale = portale,
        DataCandidatura = data,
        Stato = stato
    };

    private static CreateCandidaturaCommand NuovaCandidatura() => new(
        new DateOnly(2026, 10, 20),
        "Contoso",
        "Sviluppatore .NET",
        "LinkedIn",
        StatoCandidatura.Inviata,
        "https://example.com/offerta",
        "Nota");

    /// <summary>
    /// Verifica che la candidatura venga salvata con tutti i dati.
    /// </summary>
    [Fact]
    public async Task Create_SalvaCandidatura()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreateCandidaturaHandler(db, Orologio).Handle(NuovaCandidatura(), CancellationToken.None);

        Candidatura? salvata = await db.Candidatura.FindAsync(id);

        Assert.NotNull(salvata);
        Assert.Equal("Contoso", salvata.Azienda);
        Assert.Equal("https://example.com/offerta", salvata.LinkOfferta);
        Assert.Equal(StatoCandidatura.Inviata, salvata.Stato);
    }

    /// <summary>
    /// Verifica che la modifica aggiorni tutti i campi.
    /// </summary>
    [Fact]
    public async Task Update_AggiornaCandidatura()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura candidatura = Candidatura("Contoso", new DateOnly(2026, 10, 1));
        db.Candidatura.Add(candidatura);
        await db.SaveChangesAsync();

        bool trovata = await new UpdateCandidaturaHandler(db, Orologio).Handle(
            new UpdateCandidaturaCommand(
                candidatura.Id,
                new DateOnly(2026, 10, 2),
                "Fabrikam",
                "Tech lead",
                "Indeed",
                StatoCandidatura.Colloquio,
                null,
                "Colloquio fissato"),
            CancellationToken.None);

        Assert.True(trovata);
        Assert.Equal("Fabrikam", candidatura.Azienda);
        Assert.Equal("Tech lead", candidatura.Ruolo);
        Assert.Equal("Indeed", candidatura.Portale);
        Assert.Equal(StatoCandidatura.Colloquio, candidatura.Stato);
        Assert.Equal(new DateOnly(2026, 10, 2), candidatura.DataCandidatura);
        Assert.Equal("Colloquio fissato", candidatura.Note);
    }

    /// <summary>
    /// Verifica eliminazione di una candidatura esistente, poi inesistente,
    /// e modifica di una candidatura inesistente.
    /// </summary>
    [Fact]
    public async Task DeleteEUpdate_CandidaturaInesistente_RestituisconoFalse()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura candidatura = Candidatura("Contoso", new DateOnly(2026, 10, 1));
        db.Candidatura.Add(candidatura);
        await db.SaveChangesAsync();

        DeleteCandidaturaHandler delete = new(db);

        Assert.True(await delete.Handle(new DeleteCandidaturaCommand(candidatura.Id), CancellationToken.None));
        Assert.False(await delete.Handle(new DeleteCandidaturaCommand(candidatura.Id), CancellationToken.None));
        Assert.Empty(db.Candidatura);

        Assert.False(await new UpdateCandidaturaHandler(db, Orologio).Handle(
            new UpdateCandidaturaCommand(candidatura.Id, new DateOnly(2026, 1, 1), "A", "B", "C", StatoCandidatura.Inviata, null, null),
            CancellationToken.None));
    }

    /// <summary>
    /// Verifica filtri per stato, portale e azienda, e l'ordinamento per data.
    /// </summary>
    [Fact]
    public async Task Get_ApplicaFiltriEOrdinamento()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        db.Candidatura.AddRange(
            Candidatura("Contoso", new DateOnly(2026, 10, 1)),
            Candidatura("Contoso Italia", new DateOnly(2026, 10, 3), StatoCandidatura.Colloquio),
            Candidatura("Fabrikam", new DateOnly(2026, 10, 2), portale: "Indeed"));
        await db.SaveChangesAsync();

        GetCandidatureHandler handler = new(db);

        async Task<List<string>> Aziende(GetCandidatureQuery q) =>
            (await handler.Handle(q, CancellationToken.None)).Select(c => c.Azienda).ToList();

        Assert.Equal(["Contoso Italia", "Fabrikam", "Contoso"], await Aziende(new GetCandidatureQuery()));
        Assert.Equal(["Contoso", "Fabrikam", "Contoso Italia"], await Aziende(new GetCandidatureQuery(OrdineDecrescente: false)));
        Assert.Equal(["Contoso Italia"], await Aziende(new GetCandidatureQuery(Stato: StatoCandidatura.Colloquio)));
        Assert.Equal(["Fabrikam"], await Aziende(new GetCandidatureQuery(Portale: "Indeed")));
        Assert.Equal(["Contoso Italia", "Contoso"], await Aziende(new GetCandidatureQuery(Azienda: "Contoso")));
    }

    /// <summary>
    /// Verifica le regole dei validator di creazione e modifica.
    /// </summary>
    [Fact]
    public void Validator_RifiutanoDatiNonValidi()
    {
        CreateCandidaturaValidator create = new();

        Assert.True(create.Validate(NuovaCandidatura()).IsValid);

        var vuota = create.Validate(NuovaCandidatura() with
        {
            Azienda = "",
            Ruolo = "",
            Portale = new string('x', 101),
            LinkOfferta = new string('x', 2001),
            Note = new string('x', 2001),
            Stato = (StatoCandidatura)99
        });

        Assert.Equal(6, vuota.Errors.Count);

        UpdateCandidaturaValidator update = new();

        var modifica = update.Validate(new UpdateCandidaturaCommand(
            0, new DateOnly(2026, 1, 1), "", new string('x', 201), "", (StatoCandidatura)0, new string('x', 2001), null));

        Assert.Equal(6, modifica.Errors.Count);
        Assert.True(update.Validate(new UpdateCandidaturaCommand(
            1, new DateOnly(2026, 1, 1), "Contoso", "Dev", "LinkedIn", StatoCandidatura.Offerta, null, null)).IsValid);
    }

    /// <summary>
    /// Verifica che il link all'offerta accetti solo indirizzi http e https (audit S-06).
    /// </summary>
    [Theory]
    [InlineData("https://example.com/offerta", true)]
    [InlineData("http://example.com", true)]
    [InlineData("", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    [InlineData("www.example.com", false)]
    [InlineData("ftp://example.com", false)]
    public void Validator_LinkOfferta_SoloHttp(string link, bool valido)
    {
        CreateCandidaturaValidator create = new();

        Assert.Equal(valido, create.Validate(NuovaCandidatura() with { LinkOfferta = link }).IsValid);
    }

    #region Scheda e diario

    /// <summary>
    /// Verifica che una nuova candidatura salvi i campi della scheda (testi vuoti come null)
    /// e apra il diario con lo stato iniziale.
    /// </summary>
    [Fact]
    public async Task Create_SalvaLaSchedaEApreIlDiario()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreateCandidaturaHandler(db, Orologio).Handle(NuovaCandidatura() with
        {
            Stato = StatoCandidatura.DaValutare,
            Agenzia = " Hays ",
            Sede = "Milano",
            Modalita = ModalitaLavoro.Ibrido,
            RalIndicata = 42000m,
            RalProposta = 38000m,
            TestoAnnuncio = "   ",
            Priorita = 4
        }, CancellationToken.None);

        Candidatura salvata = await db.Candidatura.Include(c => c.Eventi).SingleAsync(c => c.Id == id);

        Assert.Equal("Hays", salvata.Agenzia);
        Assert.Equal(ModalitaLavoro.Ibrido, salvata.Modalita);
        Assert.Equal(38000m, salvata.RalProposta);
        Assert.Equal(4, salvata.Priorita);
        Assert.Null(salvata.TestoAnnuncio);

        EventoCandidatura evento = Assert.Single(salvata.Eventi);
        Assert.Equal(TipoEventoCandidatura.CambioStato, evento.Tipo);
        Assert.Equal("Candidatura registrata: Da valutare.", evento.Testo);
        Assert.Equal(new DateTime(2026, 12, 7, 18, 30, 0), evento.Data);
    }

    /// <summary>
    /// Verifica che solo un vero cambio di stato finisca nel diario.
    /// </summary>
    [Fact]
    public async Task Update_CambioDiStato_RegistratoNelDiario()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura candidatura = Candidatura("Contoso", new DateOnly(2026, 10, 1));
        db.Candidatura.Add(candidatura);
        await db.SaveChangesAsync();

        UpdateCandidaturaHandler update = new(db, Orologio);

        UpdateCandidaturaCommand Comando(StatoCandidatura stato) =>
            new(candidatura.Id, new DateOnly(2026, 10, 1), "Contoso", "Dev", "LinkedIn", stato, null, null);

        await update.Handle(Comando(StatoCandidatura.Inviata), CancellationToken.None);
        Assert.Empty(db.EventiCandidatura);

        await update.Handle(Comando(StatoCandidatura.Colloquio), CancellationToken.None);

        EventoCandidatura evento = Assert.Single(db.EventiCandidatura);
        Assert.Equal("Inviata → Colloqui", evento.Testo);
        Assert.Equal(candidatura.Id, evento.CandidaturaId);
    }

    /// <summary>
    /// Verifica il diario: voce aggiunta (testi ripuliti), candidatura inesistente, scheda con le voci
    /// dalla più recente e ultima novità, eliminazione di una voce esistente e poi inesistente.
    /// </summary>
    [Fact]
    public async Task Diario_AggiungiLeggiEdElimina()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura candidatura = Candidatura("Contoso", new DateOnly(2026, 10, 1));
        db.Candidatura.Add(candidatura);
        await db.SaveChangesAsync();

        AggiungiEventoCandidaturaHandler aggiungi = new(db);

        int? prima = await aggiungi.Handle(new AggiungiEventoCandidaturaCommand(
            candidatura.Id, new DateTime(2026, 11, 12, 10, 0, 0), TipoEventoCandidatura.Telefonata, " Laura ", " RAL 38-42k "), CancellationToken.None);
        int? seconda = await aggiungi.Handle(new AggiungiEventoCandidaturaCommand(
            candidatura.Id, new DateTime(2026, 11, 21, 15, 0, 0), TipoEventoCandidatura.Colloquio, "", "Colloquio tecnico"), CancellationToken.None);

        Assert.NotNull(prima);
        Assert.Null(await aggiungi.Handle(new AggiungiEventoCandidaturaCommand(
            999, new DateTime(2026, 11, 12), TipoEventoCandidatura.Nota, null, "x"), CancellationToken.None));

        CandidaturaDettaglioDto? scheda = await new GetCandidaturaHandler(db).Handle(new GetCandidaturaQuery(candidatura.Id), CancellationToken.None);

        Assert.NotNull(scheda);
        Assert.Equal([seconda!.Value, prima.Value], scheda.Eventi.Select(e => e.Id));
        Assert.Equal(new DateTime(2026, 11, 21, 15, 0, 0), scheda.Candidatura.UltimoEvento);
        Assert.Equal("Laura", scheda.Eventi[1].Persona);
        Assert.Equal("RAL 38-42k", scheda.Eventi[1].Testo);
        Assert.Null(scheda.Eventi[0].Persona);

        Assert.Null(await new GetCandidaturaHandler(db).Handle(new GetCandidaturaQuery(999), CancellationToken.None));

        EliminaEventoCandidaturaHandler elimina = new(db);
        Assert.True(await elimina.Handle(new EliminaEventoCandidaturaCommand(prima.Value), CancellationToken.None));
        Assert.False(await elimina.Handle(new EliminaEventoCandidaturaCommand(prima.Value), CancellationToken.None));
        Assert.Single(db.EventiCandidatura);
    }

    /// <summary>
    /// Verifica la ricerca ovunque: nel diario (testi e persone), nelle note e nell'agenzia,
    /// e l'ultima novità nell'elenco.
    /// </summary>
    [Fact]
    public async Task Get_CercaAncheNelDiario()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura contoso = Candidatura("Contoso", new DateOnly(2026, 10, 1));
        contoso.Eventi.Add(new EventoCandidatura { Data = new DateTime(2026, 11, 12), Tipo = TipoEventoCandidatura.Telefonata, Persona = "Laura", Testo = "RAL 40k" });

        Candidatura fabrikam = Candidatura("Fabrikam", new DateOnly(2026, 10, 2));
        fabrikam.Note = "Referenza di Marco";
        fabrikam.Agenzia = "Hays";

        db.Candidatura.AddRange(contoso, fabrikam);
        await db.SaveChangesAsync();

        GetCandidatureHandler handler = new(db);

        async Task<List<string>> Trovate(string testo) =>
            (await handler.Handle(new GetCandidatureQuery(Testo: testo), CancellationToken.None)).Select(c => c.Azienda).ToList();

        Assert.Equal(["Contoso"], await Trovate("40k"));
        Assert.Equal(["Contoso"], await Trovate("Laura"));
        Assert.Equal(["Fabrikam"], await Trovate("Marco"));
        Assert.Equal(["Fabrikam"], await Trovate("Hays"));
        Assert.Empty(await Trovate("Northwind"));

        var elenco = await handler.Handle(new GetCandidatureQuery(), CancellationToken.None);
        Assert.Equal(new DateTime(2026, 11, 12), elenco.Single(c => c.Azienda == "Contoso").UltimoEvento);
        Assert.Null(elenco.Single(c => c.Azienda == "Fabrikam").UltimoEvento);
    }

    /// <summary>
    /// Verifica le regole dei campi nuovi e delle voci del diario.
    /// </summary>
    [Fact]
    public void Validator_CampiNuoviEDiario()
    {
        CreateCandidaturaValidator create = new();

        var sbagliata = create.Validate(NuovaCandidatura() with
        {
            Priorita = 6,
            RalProposta = -1m,
            RalIndicata = 40000.123m,
            Modalita = (ModalitaLavoro)9,
            Sede = new string('x', 201)
        });

        Assert.Equal(5, sbagliata.Errors.Count);

        AggiungiEventoCandidaturaValidator diario = new();

        Assert.True(diario.Validate(new AggiungiEventoCandidaturaCommand(
            1, new DateTime(2026, 12, 7), TipoEventoCandidatura.Email, null, "Test tecnico entro il 20")).IsValid);

        var voce = diario.Validate(new AggiungiEventoCandidaturaCommand(
            1, default, TipoEventoCandidatura.CambioStato, new string('x', 201), " "));

        Assert.Equal(4, voce.Errors.Count);
    }


    /// <summary>
    /// Verifica gli avvisi della scheda: stesso cliente finale solo tra le candidature in corso
    /// (senza badare alle maiuscole), stessa azienda anche concluse, e le altre in corso da avvisare per prime.
    /// </summary>
    [Fact]
    public async Task Scheda_AvvisaDoppieCandidatureEChiAvvisare()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura consulenza = Candidatura("Contoso Consulting", new DateOnly(2026, 11, 3), StatoCandidatura.Colloquio);
        consulenza.ClienteFinale = "Northwind";

        Candidatura altraConsulenza = Candidatura("Fabrikam", new DateOnly(2026, 11, 20), StatoCandidatura.InContatto);
        altraConsulenza.ClienteFinale = " northwind ";
        altraConsulenza.Referente = "Paola";
        altraConsulenza.DaAvvisare = true;

        Candidatura chiusa = Candidatura("Adatum", new DateOnly(2026, 9, 1), StatoCandidatura.Rifiutata);
        chiusa.ClienteFinale = "Northwind";

        Candidatura ricandidatura = Candidatura("Contoso Consulting", new DateOnly(2026, 6, 1), StatoCandidatura.Chiusa);
        Candidatura nelBacino = Candidatura("Litware", new DateOnly(2026, 10, 1), StatoCandidatura.NelBacino);
        Candidatura daValutare = Candidatura("Tailspin", new DateOnly(2026, 12, 1), StatoCandidatura.DaValutare);

        db.Candidatura.AddRange(consulenza, altraConsulenza, chiusa, ricandidatura, nelBacino, daValutare);
        await db.SaveChangesAsync();

        CandidaturaDettaglioDto scheda = (await new GetCandidaturaHandler(db).Handle(new GetCandidaturaQuery(consulenza.Id), CancellationToken.None))!;

        Assert.Equal(["Fabrikam"], scheda.StessoCliente!.Select(c => c.Azienda));
        Assert.Equal([ricandidatura.Id], scheda.StessaAzienda!.Select(c => c.Id));

        // In corso, senza quelle da valutare; prima chi va avvisato.
        Assert.Equal(["Fabrikam", "Litware"], scheda.AltreInCorso!.Select(c => c.Azienda));
        Assert.True(scheda.AltreInCorso![0].DaAvvisare);
        Assert.Equal("Paola", scheda.AltreInCorso[0].Referente);
    }

    /// <summary>
    /// Verifica le cose da chiarire: aggiunta, candidatura inesistente, chiarita con risposta,
    /// conteggio delle aperte nella scheda e nell'elenco, eliminazione.
    /// </summary>
    [Fact]
    public async Task Domande_AggiungiChiarisciElimina()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        Candidatura candidatura = Candidatura("Contoso", new DateOnly(2026, 11, 1));
        db.Candidatura.Add(candidatura);
        await db.SaveChangesAsync();

        AggiungiDomandaCandidaturaHandler aggiungi = new(db);
        int? contratto = await aggiungi.Handle(new AggiungiDomandaCandidaturaCommand(candidatura.Id, " Contratto indeterminato? "), CancellationToken.None);
        int? modalita = await aggiungi.Handle(new AggiungiDomandaCandidaturaCommand(candidatura.Id, "Modalità di lavoro?"), CancellationToken.None);

        Assert.Null(await aggiungi.Handle(new AggiungiDomandaCandidaturaCommand(999, "x"), CancellationToken.None));

        AggiornaDomandaCandidaturaHandler aggiorna = new(db);
        Assert.True(await aggiorna.Handle(new AggiornaDomandaCandidaturaCommand(contratto!.Value, true, " Sì, metalmeccanico "), CancellationToken.None));
        Assert.False(await aggiorna.Handle(new AggiornaDomandaCandidaturaCommand(999, true, null), CancellationToken.None));

        CandidaturaDettaglioDto scheda = (await new GetCandidaturaHandler(db).Handle(new GetCandidaturaQuery(candidatura.Id), CancellationToken.None))!;

        // Prima le aperte.
        Assert.Equal([modalita!.Value, contratto.Value], scheda.Domande!.Select(d => d.Id));
        Assert.Equal("Contratto indeterminato?", scheda.Domande![1].Testo);
        Assert.Equal("Sì, metalmeccanico", scheda.Domande[1].Risposta);
        Assert.Equal(1, scheda.Candidatura.DomandeAperte);

        var elenco = await new GetCandidatureHandler(db).Handle(new GetCandidatureQuery(), CancellationToken.None);
        Assert.Equal(1, Assert.Single(elenco).DomandeAperte);

        EliminaDomandaCandidaturaHandler elimina = new(db);
        Assert.True(await elimina.Handle(new EliminaDomandaCandidaturaCommand(modalita.Value), CancellationToken.None));
        Assert.False(await elimina.Handle(new EliminaDomandaCandidaturaCommand(modalita.Value), CancellationToken.None));
    }

    /// <summary>
    /// Verifica le regole: vuote all'inizio, salvate (creando la riga), poi aggiornate senza duplicarla.
    /// </summary>
    [Fact]
    public async Task Regole_SalvateInUnaSolaRiga()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        GetRegoleCandidatureHandler leggi = new(db);
        SalvaRegoleCandidatureHandler salva = new(db);

        Assert.Equal("", await leggi.Handle(new GetRegoleCandidatureQuery(), CancellationToken.None));

        await salva.Handle(new SalvaRegoleCandidatureCommand(" Chiedere sempre il cliente. "), CancellationToken.None);
        await salva.Handle(new SalvaRegoleCandidatureCommand("Chiedere sempre il cliente.\nRAL coerente."), CancellationToken.None);

        Assert.Equal("Chiedere sempre il cliente.\nRAL coerente.", await leggi.Handle(new GetRegoleCandidatureQuery(), CancellationToken.None));
        Assert.Single(db.RegoleCandidature);
    }

    /// <summary>
    /// Verifica le regole del rapporto, della distanza, del range dell'annuncio e delle domande.
    /// </summary>
    [Fact]
    public void Validator_RapportoDistanzaRangeEDomande()
    {
        CreateCandidaturaValidator create = new();

        Assert.True(create.Validate(NuovaCandidatura() with
        {
            Tipo = TipoRapporto.Consulenza,
            ClienteFinale = "Northwind",
            DistanzaKm = 31,
            RalAnnuncioMin = 30000m,
            RalAnnuncioMax = 40000m
        }).IsValid);

        var sbagliata = create.Validate(NuovaCandidatura() with
        {
            Tipo = (TipoRapporto)9,
            DistanzaKm = -1,
            RalAnnuncioMin = 40000m,
            RalAnnuncioMax = 30000m
        });

        Assert.Equal(3, sbagliata.Errors.Count);

        Assert.False(new AggiungiDomandaCandidaturaValidator().Validate(new AggiungiDomandaCandidaturaCommand(1, " ")).IsValid);
        Assert.False(new AggiornaDomandaCandidaturaValidator().Validate(new AggiornaDomandaCandidaturaCommand(1, true, new string('x', 1001))).IsValid);
        Assert.False(new SalvaRegoleCandidatureValidator().Validate(new SalvaRegoleCandidatureCommand(new string('x', 10001))).IsValid);
    }

    #endregion
}
