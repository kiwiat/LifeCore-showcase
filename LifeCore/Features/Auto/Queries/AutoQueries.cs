using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Enums;
using LifeCore.Features.Auto.Services;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Auto.Queries;

public record VeicoloDto(
    int Id,
    string Nome,
    string? Marca,
    string? Modello,
    string? Targa,
    int? Anno,
    string? Alimentazione,
    DateOnly? DataImmatricolazione,
    int? TagliandoOgniKm,
    int? TagliandoOgniMesi,
    string? Note,
    bool Attivo,
    LibrettoDto Libretto);

/// <summary>
/// Dati della carta di circolazione che non servono alle scadenze.
/// </summary>
public record LibrettoDto(
    string? Telaio,
    int? Cilindrata,
    int? PotenzaKw,
    int? Posti,
    string? ClasseAmbientale,
    string? Pneumatici,
    string? Colore)
{
    public static readonly LibrettoDto Vuoto = new(null, null, null, null, null, null, null);
}

/// <summary>
/// Richiede i veicoli, prima quelli attivi.
/// </summary>
public record GetVeicoliQuery : IRequest<List<VeicoloDto>>;

public class GetVeicoliHandler(AppDbContext db) : IRequestHandler<GetVeicoliQuery, List<VeicoloDto>>
{
    public Task<List<VeicoloDto>> Handle(GetVeicoliQuery query, CancellationToken ct) =>
        db.Veicoli.AsNoTracking()
            .OrderByDescending(v => v.Attivo).ThenBy(v => v.Nome)
            .Select(v => GetDashboardVeicoloHandler.Dto(v))
            .ToListAsync(ct);
}

public record LetturaKmDto(int Id, DateOnly Data, int Km);

public record InterventoDto(
    int Id,
    TipoIntervento Tipo,
    DateOnly Data,
    int? Km,
    string? Luogo,
    decimal? Costo,
    string? Descrizione,
    string? Esito,
    DateOnly? ValidoFino,
    string? Note);

/// <summary>
/// Ultimo esito di una voce della checklist; <see langword="null"/> se mai controllata.
/// </summary>
public record StatoVoceDto(int VoceId, string Nome, EsitoControllo? UltimoEsito, DateOnly? DataUltimo, string? Nota);

public record ControlloDto(int Id, DateOnly Data, int? Km, string? Note, int VociOk, int VociDaTenereDOcchio, int VociDaSistemare);

public record OggettoDto(int Id, string Nome, bool Presente, DateOnly? Scadenza, string? Note, StatoScadenza StatoScadenza);

/// <summary>
/// Riepilogo di un veicolo per la dashboard: chilometri, stime e costi.
/// </summary>
/// <param name="KmAttuali">Il più alto tra letture, interventi e controlli.</param>
/// <param name="KmAnno">Stima dalle letture (servono almeno 30 giorni di storico).</param>
/// <param name="CostiAnno">Costi degli interventi registrati nell'anno in corso.</param>
/// <param name="SpeseAutoMovimentiAnno">Uscite dei movimenti in categoria "Auto" nell'anno in corso (di tutti i veicoli).</param>
public record DashboardVeicoloDto(
    VeicoloDto Veicolo,
    int? KmAttuali,
    DateOnly? DataKm,
    int? KmAnno,
    List<ScadenzaDto> Scadenze,
    List<InterventoDto> Interventi,
    List<LetturaKmDto> Letture,
    List<StatoVoceDto> StatoControlli,
    List<ControlloDto> Controlli,
    List<OggettoDto> Oggetti,
    decimal CostiAnno,
    decimal CostiTotali,
    decimal SpeseAutoMovimentiAnno);

/// <summary>
/// Richiede tutto quello che serve alla dashboard di un veicolo.
/// </summary>
public record GetDashboardVeicoloQuery(int VeicoloId) : IRequest<DashboardVeicoloDto?>;

public class GetDashboardVeicoloHandler(AppDbContext db, TimeProvider timeProvider)
    : IRequestHandler<GetDashboardVeicoloQuery, DashboardVeicoloDto?>
{
    public static VeicoloDto Dto(Veicolo v) => new(
        v.Id, v.Nome, v.Marca, v.Modello, v.Targa, v.Anno, v.Alimentazione,
        v.DataImmatricolazione, v.TagliandoOgniKm, v.TagliandoOgniMesi, v.Note, v.Attivo,
        new LibrettoDto(v.Telaio, v.Cilindrata, v.PotenzaKw, v.Posti, v.ClasseAmbientale, v.Pneumatici, v.Colore));

    public async Task<DashboardVeicoloDto?> Handle(GetDashboardVeicoloQuery query, CancellationToken ct)
    {
        var veicolo = await db.Veicoli.AsNoTracking().FirstOrDefaultAsync(v => v.Id == query.VeicoloId, ct);

        if (veicolo is null)
            return null;

        var oggi = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var inizioAnno = new DateOnly(oggi.Year, 1, 1);

        var interventi = await db.InterventiVeicolo.AsNoTracking()
            .Where(i => i.VeicoloId == veicolo.Id)
            .OrderByDescending(i => i.Data).ThenByDescending(i => i.Id)
            .ToListAsync(ct);

        var letture = await db.LettureKm.AsNoTracking()
            .Where(l => l.VeicoloId == veicolo.Id)
            .OrderByDescending(l => l.Data).ThenByDescending(l => l.Id)
            .ToListAsync(ct);

        var controlli = await db.ControlliVeicolo.AsNoTracking()
            .Where(c => c.VeicoloId == veicolo.Id)
            .Include(c => c.Esiti)
            .OrderByDescending(c => c.Data).ThenByDescending(c => c.Id)
            .ToListAsync(ct);

        var voci = await db.VociControllo.AsNoTracking()
            .Where(v => v.VeicoloId == veicolo.Id)
            .OrderBy(v => v.Ordine).ThenBy(v => v.Id)
            .ToListAsync(ct);

        var oggetti = await db.OggettiABordo.AsNoTracking()
            .Where(o => o.VeicoloId == veicolo.Id)
            .OrderBy(o => o.Nome)
            .ToListAsync(ct);

        var spese = await db.Movimenti
            .Where(m => m.Tipo == TipoMovimento.Uscita && m.CategoriaId == Categoria.IdAuto && m.Data >= inizioAnno && m.Data <= oggi)
            .SumAsync(m => m.Importo, ct);

        var (kmAttuali, dataKm) = KmAttuali(letture, interventi, controlli);

        return new DashboardVeicoloDto(
            Dto(veicolo),
            kmAttuali,
            dataKm,
            KmAnno(letture),
            CalcoloScadenze.Calcola(veicolo, interventi, kmAttuali, oggi),
            interventi.Select(i => new InterventoDto(i.Id, i.Tipo, i.Data, i.Km, i.Luogo, i.Costo, i.Descrizione, i.Esito, i.ValidoFino, i.Note)).ToList(),
            letture.Select(l => new LetturaKmDto(l.Id, l.Data, l.Km)).ToList(),
            StatoControlli(voci, controlli),
            controlli.Select(c => new ControlloDto(
                c.Id, c.Data, c.Km, c.Note,
                c.Esiti.Count(e => e.Esito == EsitoControllo.Ok),
                c.Esiti.Count(e => e.Esito == EsitoControllo.DaTenereDOcchio),
                c.Esiti.Count(e => e.Esito == EsitoControllo.DaSistemare))).ToList(),
            oggetti.Select(o => new OggettoDto(o.Id, o.Nome, o.Presente, o.Scadenza, o.Note, StatoOggetto(o, oggi))).ToList(),
            interventi.Where(i => i.Data >= inizioAnno).Sum(i => i.Costo ?? 0),
            interventi.Sum(i => i.Costo ?? 0),
            spese);
    }

    /// <summary>
    /// Chilometraggio più alto noto, da letture, interventi e controlli.
    /// </summary>
    public static (int? Km, DateOnly? Data) KmAttuali(
        IEnumerable<LetturaKm> letture,
        IEnumerable<InterventoVeicolo> interventi,
        IEnumerable<ControlloVeicolo> controlli)
    {
        var tutte = letture.Select(l => (Km: (int?)l.Km, l.Data))
            .Concat(interventi.Select(i => (i.Km, i.Data)))
            .Concat(controlli.Select(c => (c.Km, c.Data)))
            .Where(x => x.Km.HasValue)
            .OrderByDescending(x => x.Km)
            .ToList();

        return tutte.Count == 0 ? (null, null) : (tutte[0].Km, tutte[0].Data);
    }

    /// <summary>
    /// Km all'anno dalle letture: differenza tra la prima e l'ultima, riportata a 365 giorni.
    /// </summary>
    public static int? KmAnno(IReadOnlyList<LetturaKm> letture)
    {
        if (letture.Count < 2)
            return null;

        var prima = letture.MinBy(l => l.Data)!;
        var ultima = letture.MaxBy(l => l.Data)!;
        var giorni = ultima.Data.DayNumber - prima.Data.DayNumber;

        return giorni < 30 ? null : (int)Math.Round((ultima.Km - prima.Km) * 365.0 / giorni);
    }

    private static List<StatoVoceDto> StatoControlli(List<VoceControllo> voci, List<ControlloVeicolo> controlli) =>
        voci.Select(voce =>
        {
            // I controlli sono già dal più recente: il primo che contiene la voce è l'ultimo esito.
            var ultimo = controlli
                .Select(c => (c.Data, Esito: c.Esiti.FirstOrDefault(e => e.VoceId == voce.Id)))
                .FirstOrDefault(x => x.Esito is not null);

            return new StatoVoceDto(voce.Id, voce.Nome, ultimo.Esito?.Esito, ultimo.Esito is null ? null : ultimo.Data, ultimo.Esito?.Nota);
        }).ToList();

    private static StatoScadenza StatoOggetto(OggettoABordo oggetto, DateOnly oggi) => oggetto.Scadenza switch
    {
        null => StatoScadenza.Sconosciuta,
        { } s when s < oggi => StatoScadenza.Scaduta,
        { } s when s.DayNumber - oggi.DayNumber <= CalcoloScadenze.GiorniPreavviso => StatoScadenza.InArrivo,
        _ => StatoScadenza.Ok
    };
}
