using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Services;
using LifeCore.Features.Ricorrenze.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Statistiche.Queries;

/// <summary>
/// Richiede le statistiche di un mese.
/// </summary>
/// <param name="Anno">Anno; insieme a <paramref name="Mese"/>, oppure entrambi <see langword="null"/> per il mese in corso.</param>
/// <param name="Mese">Mese (1-12).</param>
public record GetStatisticheQuery(int? Anno = null, int? Mese = null)
    : IRequest<StatisticheDto>;

/// <summary>
/// Calcola le statistiche. Le somme sono fatte da SQL Server
/// raggruppando per mese; in memoria restano solo pochi totali.
/// </summary>
public class GetStatisticheHandler(AppDbContext db, TimeProvider timeProvider, CalcoloSaldi calcoloSaldi)
    : IRequestHandler<GetStatisticheQuery, StatisticheDto>
{
    /// <summary>
    /// Mesi mostrati nell'andamento.
    /// </summary>
    private const int MesiAndamento = 12;

    /// <summary>
    /// Giorni usati per la media giornaliera delle spese variabili.
    /// </summary>
    private const int GiorniMediaVariabile = 90;

    public async Task<StatisticheDto> Handle(GetStatisticheQuery query, CancellationToken ct)
    {
        var oggi = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        var inizioMese = query is { Anno: { } anno, Mese: { } mese }
            ? new DateOnly(anno, mese, 1)
            : new DateOnly(oggi.Year, oggi.Month, 1);

        var fineMese = inizioMese.AddMonths(1).AddDays(-1);

        // Due mesi in più dei 12 mostrati, per la media mobile dei primi;
        // coprono anche i tre mesi prima di quello analizzato.
        var inizioFinestra = inizioMese.AddMonths(-(MesiAndamento + 1));

        var mesi = await TotaliPerMeseAsync(inizioFinestra, fineMese, ct);
        var saldi = await SaldiPerMeseAsync(inizioFinestra, fineMese, ct);

        RiepilogoMeseDto Mese(int indietro) => mesi.GetValueOrDefault(inizioMese.AddMonths(-indietro), Vuoto);

        var precedenti = new[] { Mese(1), Mese(2), Mese(3) };

        var inizioAnno = new DateOnly(inizioMese.Year, 1, 1);
        var investimenti = new InvestimentiDto(
            Mese(0).Investito - Mese(0).RoundUp - Mese(0).Saveback,
            Mese(0).RoundUp,
            Mese(0).Saveback,
            Mese(0).Investito,
            await InvestitoAsync(inizioAnno, fineMese, ct),
            await InvestitoAsync(DateOnly.MinValue, fineMese, ct),
            saldi.GetValueOrDefault(inizioMese).Deposito);

        return new StatisticheDto(
            inizioMese.Year,
            inizioMese.Month,
            Mese(0),
            Mese(1),
            Riepilogo(
                precedenti.Average(m => m.Entrate),
                precedenti.Average(m => m.Uscite),
                precedenti.Average(m => m.RoundUp),
                precedenti.Average(m => m.Saveback),
                precedenti.Average(m => m.Investito)),
            inizioMese.Year == oggi.Year && inizioMese.Month == oggi.Month
                ? await PrevisioneAsync(oggi, fineMese, Mese(0), ct)
                : null,
            Andamento(mesi, saldi, inizioFinestra, inizioMese),
            await UscitePerCategoriaAsync(inizioMese, fineMese, ct),
            await SpesePiuGrandiAsync(inizioMese, fineMese, ct),
            await RicorrentiAsync(ct),
            investimenti);
    }

    private static readonly RiepilogoMeseDto Vuoto = new(0, 0, 0, null);

    /// <summary>
    /// Il risparmio è quanto cresce il patrimonio: entrate e saveback meno le spese.
    /// Round-up e trasferimenti spostano soldi tra i propri conti, non lo cambiano.
    /// </summary>
    private static RiepilogoMeseDto Riepilogo(
        decimal entrate,
        decimal uscite,
        decimal roundUp = 0,
        decimal saveback = 0,
        decimal investito = 0)
    {
        var guadagnato = entrate + saveback;
        var risparmio = guadagnato - uscite;

        return new RiepilogoMeseDto(
            entrate,
            uscite,
            risparmio,
            guadagnato > 0 ? Math.Round(risparmio / guadagnato * 100, 1) : null,
            roundUp,
            saveback,
            investito);
    }

    /// <summary>
    /// Capitale messo nel deposito tra due date: trasferimenti verso il deposito,
    /// meno quelli in uscita dal deposito, più round-up e saveback.
    /// Conta dalla data del saldo iniziale del deposito, come il suo saldo.
    /// </summary>
    private async Task<decimal> InvestitoAsync(DateOnly dal, DateOnly al, CancellationToken ct)
    {
        var deposito = await db.Conti.AsNoTracking().FirstOrDefaultAsync(c => c.Id == Conto.IdDeposito, ct);

        if (deposito is null)
            return 0;

        var totali = await calcoloSaldi.TotaliAsync(deposito, dal, al, ct);

        return totali.TrasferitoIn - totali.TrasferitoOut + totali.RoundUpIn + totali.SavebackIn;
    }

    /// <summary>
    /// Entrate, uscite e investimenti di ogni mese dell'intervallo, indicizzati per primo giorno del mese.
    /// I mesi senza movimenti non compaiono.
    /// </summary>
    private async Task<Dictionary<DateOnly, RiepilogoMeseDto>> TotaliPerMeseAsync(
        DateOnly dal,
        DateOnly al,
        CancellationToken ct)
    {
        var righe = await db.Movimenti
            .Where(m => m.Data >= dal && m.Data <= al)
            .GroupBy(m => new { m.Data.Year, m.Data.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Entrate = g.Sum(m => m.Tipo == TipoMovimento.Entrata ? m.Importo : 0),
                Uscite = g.Sum(m => m.Tipo == TipoMovimento.Uscita ? m.Importo : 0),
                VersoDeposito = g.Sum(m => m.Tipo == TipoMovimento.Trasferimento && m.ContoDestinazioneId == Conto.IdDeposito ? m.Importo : 0),
                DalDeposito = g.Sum(m => m.Tipo == TipoMovimento.Trasferimento && m.ContoId == Conto.IdDeposito ? m.Importo : 0),
                RoundUp = g.Sum(m => m.RoundUp),
                Saveback = g.Sum(m => m.Saveback)
            })
            .ToListAsync(ct);

        return righe.ToDictionary(
            r => new DateOnly(r.Year, r.Month, 1),
            r => Riepilogo(
                r.Entrate,
                r.Uscite,
                r.RoundUp,
                r.Saveback,
                r.VersoDeposito - r.DalDeposito + r.RoundUp + r.Saveback));
    }

    /// <summary>
    /// Saldi di liquidità e deposito a fine di ogni mese dell'intervallo, indicizzati per primo giorno del mese.
    /// Ogni conto parte dal suo saldo iniziale e conta i movimenti dalla sua data in poi.
    /// </summary>
    private async Task<Dictionary<DateOnly, (decimal Liquidita, decimal Deposito)>> SaldiPerMeseAsync(
        DateOnly inizioFinestra,
        DateOnly fineMese,
        CancellationToken ct)
    {
        var risultato = new Dictionary<DateOnly, (decimal Liquidita, decimal Deposito)>();

        foreach (var conto in await db.Conti.AsNoTracking().ToListAsync(ct))
        {
            var saldo = conto.SaldoIniziale
                        + (await calcoloSaldi.TotaliAsync(conto, null, inizioFinestra.AddDays(-1), ct)).Variazione;

            var perMese = await calcoloSaldi.TotaliPerMeseAsync(conto, inizioFinestra, fineMese, ct);

            for (var mese = inizioFinestra; mese <= fineMese; mese = mese.AddMonths(1))
            {
                saldo += perMese.GetValueOrDefault(mese, TotaliConto.Zero).Variazione;

                var (liquidita, deposito) = risultato.GetValueOrDefault(mese);

                risultato[mese] = conto.Tipo == TipoConto.Investimento
                    ? (liquidita, deposito + saldo)
                    : (liquidita + saldo, deposito);
            }
        }

        return risultato;
    }

    private static List<AndamentoMeseDto> Andamento(
        Dictionary<DateOnly, RiepilogoMeseDto> mesi,
        Dictionary<DateOnly, (decimal Liquidita, decimal Deposito)> saldi,
        DateOnly inizioFinestra,
        DateOnly ultimoMese)
    {
        var risultato = new List<AndamentoMeseDto>();
        var risparmi = new List<decimal>();

        for (var mese = inizioFinestra; mese <= ultimoMese; mese = mese.AddMonths(1))
        {
            var totali = mesi.GetValueOrDefault(mese, Vuoto);
            var saldo = saldi.GetValueOrDefault(mese);

            risparmi.Add(totali.Risparmio);

            // I primi due mesi della finestra servono solo a calcolare la media mobile.
            if (risparmi.Count <= 2)
                continue;

            risultato.Add(new AndamentoMeseDto(
                mese.Year,
                mese.Month,
                totali.Entrate,
                totali.Uscite,
                totali.Risparmio,
                totali.TassoRisparmio,
                Math.Round(risparmi.TakeLast(3).Average(), 2),
                saldo.Liquidita,
                totali.RoundUp,
                saldo.Deposito,
                totali.Investito));
        }

        return risultato;
    }

    /// <summary>
    /// Stima il risparmio a fine mese: quanto è già successo, più le ricorrenze
    /// ancora attese nel mese, più le spese variabili stimate sui giorni rimasti.
    /// </summary>
    private async Task<PrevisioneDto> PrevisioneAsync(
        DateOnly oggi,
        DateOnly fineMese,
        RiepilogoMeseDto finora,
        CancellationToken ct)
    {
        var inizioMese = new DateOnly(oggi.Year, oggi.Month, 1);
        decimal entrateAttese = 0;
        decimal usciteAttese = 0;

        // Scadenze del mese non ancora elaborate dal job.
        var ricorrenze = await db.Ricorrenze
            .AsNoTracking()
            .Where(r => r.Attiva)
            .ToListAsync(ct);

        foreach (var ricorrenza in ricorrenze)
        {
            var scadenze = ScadenzeNonElaborate(ricorrenza, fineMese).Count(d => d >= inizioMese);

            // I trasferimenti (es. PAC) non cambiano il risparmio: spostano soldi tra i propri conti.
            if (ricorrenza.Tipo == TipoMovimento.Entrata)
                entrateAttese += scadenze * ricorrenza.Importo;
            else if (ricorrenza.Tipo == TipoMovimento.Uscita)
                usciteAttese += scadenze * ricorrenza.Importo;
        }

        // Proposte del mese non ancora confermate: sono attese anche loro.
        var proposte = await db.MovimentiDaConfermare
            .Where(p => p.Data >= inizioMese && p.Data <= fineMese)
            .GroupBy(p => p.Tipo)
            .Select(g => new { Tipo = g.Key, Totale = g.Sum(p => p.Importo) })
            .ToListAsync(ct);

        entrateAttese += proposte.Where(p => p.Tipo == TipoMovimento.Entrata).Sum(p => p.Totale);
        usciteAttese += proposte.Where(p => p.Tipo == TipoMovimento.Uscita).Sum(p => p.Totale);

        var mediaGiornaliera = await MediaGiornalieraVariabileAsync(oggi, ct);
        var giorniRimanenti = fineMese.DayNumber - oggi.DayNumber;
        var variabiliStimate = Math.Round(mediaGiornaliera * giorniRimanenti, 2);

        return new PrevisioneDto(
            entrateAttese,
            usciteAttese,
            mediaGiornaliera,
            giorniRimanenti,
            variabiliStimate,
            finora.Risparmio + entrateAttese - usciteAttese - variabiliStimate);
    }

    private static IEnumerable<DateOnly> ScadenzeNonElaborate(Ricorrenza ricorrenza, DateOnly finoA)
    {
        for (var indice = ricorrenza.OccorrenzeGenerate; ; indice++)
        {
            if (ricorrenza.NumeroOccorrenze.HasValue && indice >= ricorrenza.NumeroOccorrenze.Value)
                yield break;

            var data = ricorrenza.DataOccorrenza(indice);

            if (data > finoA || (ricorrenza.DataFine.HasValue && data > ricorrenza.DataFine.Value))
                yield break;

            yield return data;
        }
    }

    /// <summary>
    /// Media giornaliera delle uscite inserite a mano (le "variabili") negli ultimi 90 giorni.
    /// Se i movimenti registrati coprono meno giorni, divide solo per quelli.
    /// </summary>
    private async Task<decimal> MediaGiornalieraVariabileAsync(DateOnly oggi, CancellationToken ct)
    {
        var dal = oggi.AddDays(-(GiorniMediaVariabile - 1));

        var primoMovimento = await db.Movimenti
            .OrderBy(m => m.Data)
            .Select(m => (DateOnly?)m.Data)
            .FirstOrDefaultAsync(ct);

        if (primoMovimento is null || primoMovimento > oggi)
            return 0;

        if (primoMovimento > dal)
            dal = primoMovimento.Value;

        var totale = await db.Movimenti
            .Where(m => m.Tipo == TipoMovimento.Uscita &&
                        m.Origine == OrigineMovimento.Manuale &&
                        m.Data >= dal &&
                        m.Data <= oggi)
            .SumAsync(m => m.Importo, ct);

        return Math.Round(totale / (oggi.DayNumber - dal.DayNumber + 1), 2);
    }

    private async Task<List<CategoriaSpesaDto>> UscitePerCategoriaAsync(
        DateOnly inizioMese,
        DateOnly fineMese,
        CancellationToken ct)
    {
        var dal = inizioMese.AddMonths(-3);

        var righe = await db.Movimenti
            .Where(m => m.Tipo == TipoMovimento.Uscita && m.Data >= dal && m.Data <= fineMese)
            .GroupBy(m => new
            {
                m.CategoriaId,
                Nome = m.Categoria != null ? m.Categoria.Nome : string.Empty,
                NelMese = m.Data >= inizioMese
            })
            .Select(g => new { g.Key.CategoriaId, g.Key.Nome, g.Key.NelMese, Totale = g.Sum(m => m.Importo) })
            .ToListAsync(ct);

        return righe
            .GroupBy(r => new { r.CategoriaId, r.Nome })
            .Select(g => new CategoriaSpesaDto(
                g.Key.CategoriaId,
                g.Key.Nome,
                g.Where(r => r.NelMese).Sum(r => r.Totale),
                Math.Round(g.Where(r => !r.NelMese).Sum(r => r.Totale) / 3, 2)))
            .OrderByDescending(c => c.Totale)
            .ThenByDescending(c => c.MediaTreMesi)
            .ToList();
    }

    private Task<List<SpesaDto>> SpesePiuGrandiAsync(
        DateOnly inizioMese,
        DateOnly fineMese,
        CancellationToken ct)
    {
        return db.Movimenti
            .AsNoTracking()
            .Where(m => m.Tipo == TipoMovimento.Uscita && m.Data >= inizioMese && m.Data <= fineMese)
            .OrderByDescending(m => m.Importo)
            .ThenByDescending(m => m.Data)
            .Take(5)
            .Select(m => new SpesaDto(
                m.Id,
                m.Data,
                m.Descrizione,
                m.Categoria != null ? m.Categoria.Nome : string.Empty,
                m.Importo))
            .ToListAsync(ct);
    }

    private async Task<RicorrentiDto> RicorrentiAsync(CancellationToken ct)
    {
        var ricorrenze = await db.Ricorrenze
            .AsNoTracking()
            .Where(r => r.Attiva)
            .ToListAsync(ct);

        static decimal AlMese(Ricorrenza r) =>
            r.Frequenza == FrequenzaRicorrenza.Annuale ? r.Importo / 12 : r.Importo;

        var uscite = ricorrenze.Where(r => r.Tipo == TipoMovimento.Uscita).ToList();

        var usciteMensili = Math.Round(uscite.Sum(AlMese), 2);
        var entrateMensili = Math.Round(ricorrenze.Where(r => r.Tipo == TipoMovimento.Entrata).Sum(AlMese), 2);

        var senzaFine = uscite
            .Where(r => r.NumeroOccorrenze is null && r.DataFine is null)
            .Select(r => new CostoAnnuoDto(
                r.Id,
                r.Descrizione,
                r.Frequenza == FrequenzaRicorrenza.Annuale ? r.Importo : r.Importo * 12))
            .OrderByDescending(c => c.CostoAnnuo)
            .ToList();

        var rate = uscite
            .Where(r => r.NumeroOccorrenze.HasValue && r.OccorrenzeGenerate < r.NumeroOccorrenze.Value)
            .Select(r =>
            {
                var rimanenti = r.NumeroOccorrenze!.Value - r.OccorrenzeGenerate;

                return new RataResiduaDto(
                    r.Id,
                    r.Descrizione,
                    rimanenti,
                    r.NumeroOccorrenze.Value,
                    rimanenti * r.Importo,
                    r.DataOccorrenza(r.NumeroOccorrenze.Value - 1));
            })
            .OrderBy(r => r.UltimaRata)
            .ToList();

        return new RicorrentiDto(
            usciteMensili,
            entrateMensili,
            entrateMensili - usciteMensili,
            senzaFine,
            rate);
    }
}
