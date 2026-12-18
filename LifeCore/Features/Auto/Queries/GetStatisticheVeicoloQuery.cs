using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Enums;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Auto.Queries;

/// <summary>
/// Un chilometraggio noto (da lettura, intervento o controllo).
/// </summary>
public record PuntoKmDto(DateOnly Data, int Km);

public record SpesaTipoDto(TipoIntervento Tipo, decimal Totale);

/// <summary>
/// Un anno: costi degli interventi per tipo, movimenti in categoria «Auto» e km percorsi
/// (dall'ultimo chilometraggio noto dell'anno prima, o dal primo dell'anno se è il primo).
/// </summary>
public record AnnoVeicoloDto(int Anno, List<SpesaTipoDto> InterventiPerTipo, decimal Interventi, decimal MovimentiAuto, int? KmPercorsi);

/// <summary>
/// Statistiche di un veicolo. I costi al km sono due e non si sommano: chi registra in Movimenti
/// anche il pagamento degli interventi li conterebbe due volte.
/// </summary>
public record StatisticheVeicoloDto(
    DateOnly? Dal,
    int? KmPercorsi,
    decimal? CostoKmInterventi,
    decimal? CostoKmMovimenti,
    List<AnnoVeicoloDto> Anni,
    List<PuntoKmDto> Km);

public record GetStatisticheVeicoloQuery(int VeicoloId) : IRequest<StatisticheVeicoloDto?>;

public class GetStatisticheVeicoloHandler(AppDbContext db, TimeProvider timeProvider)
    : IRequestHandler<GetStatisticheVeicoloQuery, StatisticheVeicoloDto?>
{
    public async Task<StatisticheVeicoloDto?> Handle(GetStatisticheVeicoloQuery query, CancellationToken ct)
    {
        if (!await db.Veicoli.AnyAsync(v => v.Id == query.VeicoloId, ct))
            return null;

        var oggi = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        var interventi = await db.InterventiVeicolo.AsNoTracking()
            .Where(i => i.VeicoloId == query.VeicoloId)
            .Select(i => new { i.Data, i.Tipo, i.Costo, i.Km })
            .ToListAsync(ct);

        var km = (await db.LettureKm.AsNoTracking()
                .Where(l => l.VeicoloId == query.VeicoloId)
                .Select(l => new PuntoKmDto(l.Data, l.Km))
                .ToListAsync(ct))
            .Concat(interventi.Where(i => i.Km.HasValue).Select(i => new PuntoKmDto(i.Data, i.Km!.Value)))
            .Concat(await db.ControlliVeicolo.AsNoTracking()
                .Where(c => c.VeicoloId == query.VeicoloId && c.Km != null)
                .Select(c => new PuntoKmDto(c.Data, c.Km!.Value))
                .ToListAsync(ct))
            .OrderBy(p => p.Data).ThenBy(p => p.Km)
            .ToList();

        // I movimenti contano dal primo dato dell'auto: prima l'auto poteva non esserci.
        DateOnly? dal = km.Select(p => (DateOnly?)p.Data)
            .Concat(interventi.Select(i => (DateOnly?)i.Data))
            .Min();

        var movimenti = dal is { } inizio
            ? await db.Movimenti.AsNoTracking()
                .Where(m => m.Tipo == TipoMovimento.Uscita && m.CategoriaId == Categoria.IdAuto && m.Data >= inizio && m.Data <= oggi)
                .Select(m => new { m.Data, m.Importo })
                .ToListAsync(ct)
            : [];

        int? kmPercorsi = km.Count < 2 ? null : km.Max(p => p.Km) - km.Min(p => p.Km);
        var totaleInterventi = interventi.Sum(i => i.Costo ?? 0);
        var totaleMovimenti = movimenti.Sum(m => m.Importo);

        var anni = dal is { } primo
            ? Enumerable.Range(primo.Year, oggi.Year - primo.Year + 1).Select(anno =>
            {
                var interventiAnno = interventi.Where(i => i.Data.Year == anno && i.Costo > 0).ToList();
                return new AnnoVeicoloDto(
                    anno,
                    interventiAnno.GroupBy(i => i.Tipo).OrderBy(g => g.Key)
                        .Select(g => new SpesaTipoDto(g.Key, g.Sum(i => i.Costo!.Value))).ToList(),
                    interventiAnno.Sum(i => i.Costo!.Value),
                    movimenti.Where(m => m.Data.Year == anno).Sum(m => m.Importo),
                    KmPercorsiNellAnno(km, anno));
            }).ToList()
            : [];

        return new StatisticheVeicoloDto(
            dal,
            kmPercorsi,
            kmPercorsi > 0 ? Math.Round(totaleInterventi / kmPercorsi.Value, 3) : null,
            kmPercorsi > 0 ? Math.Round(totaleMovimenti / kmPercorsi.Value, 3) : null,
            anni,
            km);
    }

    /// <summary>
    /// Km dell'anno: il più alto dell'anno meno l'ultimo noto prima dell'anno
    /// (per il primo anno, meno il più basso dell'anno). <see langword="null"/> se l'anno non ha chilometraggi.
    /// </summary>
    public static int? KmPercorsiNellAnno(IReadOnlyList<PuntoKmDto> km, int anno)
    {
        var dellAnno = km.Where(p => p.Data.Year == anno).ToList();
        if (dellAnno.Count == 0)
            return null;

        var prima = km.Where(p => p.Data.Year < anno).Select(p => (int?)p.Km).Max();
        var partenza = prima ?? dellAnno.Min(p => p.Km);

        return Math.Max(0, dellAnno.Max(p => p.Km) - partenza);
    }
}
