using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Movimenti.Services;

/// <summary>
/// Movimenti di un conto in un periodo, divisi per natura.
/// </summary>
/// <param name="Entrate">Entrate sul conto.</param>
/// <param name="Uscite">Uscite (spese) dal conto.</param>
/// <param name="TrasferitoIn">Trasferimenti ricevuti da altri conti.</param>
/// <param name="TrasferitoOut">Trasferimenti verso altri conti.</param>
/// <param name="RoundUpOut">Round-up delle spese pagate da questo conto (escono da qui).</param>
/// <param name="RoundUpIn">Round-up versati in questo conto (solo deposito).</param>
/// <param name="SavebackIn">Saveback versato dalla banca in questo conto (solo deposito).</param>
public record TotaliConto(
    decimal Entrate,
    decimal Uscite,
    decimal TrasferitoIn,
    decimal TrasferitoOut,
    decimal RoundUpOut,
    decimal RoundUpIn,
    decimal SavebackIn)
{
    public static readonly TotaliConto Zero = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    /// Di quanto cambia il saldo del conto.
    /// </summary>
    public decimal Variazione =>
        Entrate - Uscite + TrasferitoIn - TrasferitoOut - RoundUpOut + RoundUpIn + SavebackIn;
}

/// <summary>
/// Saldo di un conto: <c>SaldoIniziale + Totali.Variazione</c>.
/// Per un deposito, <paramref name="Profitto"/> è l'ultimo profitto inserito (solo informativo).
/// </summary>
public record SaldoConto(Conto Conto, TotaliConto Totali, ProfittoDeposito? Profitto = null)
{
    /// <summary>
    /// Saldo dai movimenti: per il deposito è il capitale versato.
    /// </summary>
    public decimal Saldo => Conto.SaldoIniziale + Totali.Variazione;

    /// <summary>
    /// Valore: saldo più l'ultimo profitto (o perdita) inserito.
    /// </summary>
    public decimal Valore => Saldo + (Profitto?.Profitto ?? 0);
}

/// <summary>
/// Calcola i saldi dei conti dai movimenti. Nessun saldo è salvato: correggere
/// un movimento vecchio aggiorna tutto da solo.
/// </summary>
/// <remarks>
/// Round-up e saveback non sono movimenti a sé: stanno sulle uscite pagate con carta.
/// Il round-up esce dal conto della spesa ed entra nel deposito ETF; il saveback entra
/// nel deposito senza uscire da nessun conto (lo versa la banca).
/// Per ogni conto contano solo i movimenti dopo la data del saldo iniziale (che vale a fine giornata).
/// </remarks>
public class CalcoloSaldi(AppDbContext db)
{
    public async Task<List<SaldoConto>> SaldiAsync(DateOnly? al, CancellationToken ct)
    {
        var conti = await db.Conti.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct);
        var risultato = new List<SaldoConto>(conti.Count);

        foreach (var conto in conti)
        {
            var totali = await TotaliAsync(conto, null, al, ct);
            risultato.Add(new SaldoConto(conto, totali, await UltimoProfittoAsync(conto.Id, al, ct)));
        }

        return risultato;
    }

    /// <summary>
    /// Ultimo profitto inserito per il conto, fino alla data indicata.
    /// </summary>
    public Task<ProfittoDeposito?> UltimoProfittoAsync(int contoId, DateOnly? al, CancellationToken ct) =>
        db.ProfittiDeposito
            .AsNoTracking()
            .Where(p => p.ContoId == contoId && (al == null || p.Data <= al))
            .OrderByDescending(p => p.Data)
            .ThenByDescending(p => p.Id)
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Totali del conto tra due date (comprese), a partire dalla data del suo saldo iniziale.
    /// </summary>
    public async Task<TotaliConto> TotaliAsync(Conto conto, DateOnly? dal, DateOnly? al, CancellationToken ct)
    {
        var mesi = await TotaliPerMeseAsync(conto, dal ?? DateOnly.MinValue, al ?? DateOnly.MaxValue, ct);

        return mesi.Values.Aggregate(TotaliConto.Zero, (a, b) => new TotaliConto(
            a.Entrate + b.Entrate,
            a.Uscite + b.Uscite,
            a.TrasferitoIn + b.TrasferitoIn,
            a.TrasferitoOut + b.TrasferitoOut,
            a.RoundUpOut + b.RoundUpOut,
            a.RoundUpIn + b.RoundUpIn,
            a.SavebackIn + b.SavebackIn));
    }

    /// <summary>
    /// Totali del conto mese per mese, indicizzati per primo giorno del mese.
    /// Le somme condizionate diventano un'unica query SQL.
    /// </summary>
    public async Task<Dictionary<DateOnly, TotaliConto>> TotaliPerMeseAsync(
        Conto conto,
        DateOnly dal,
        DateOnly al,
        CancellationToken ct)
    {
        var id = conto.Id;
        var deposito = id == Conto.IdDeposito;

        var righe = await Movimenti(conto, dal, al)
            .GroupBy(m => new { m.Data.Year, m.Data.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Entrate = g.Sum(m => m.Tipo == TipoMovimento.Entrata && m.ContoId == id ? m.Importo : 0),
                Uscite = g.Sum(m => m.Tipo == TipoMovimento.Uscita && m.ContoId == id ? m.Importo : 0),
                TrasferitoIn = g.Sum(m => m.Tipo == TipoMovimento.Trasferimento && m.ContoDestinazioneId == id ? m.Importo : 0),
                TrasferitoOut = g.Sum(m => m.Tipo == TipoMovimento.Trasferimento && m.ContoId == id ? m.Importo : 0),
                RoundUpOut = g.Sum(m => m.ContoId == id ? m.RoundUp : 0),
                RoundUp = g.Sum(m => m.RoundUp),
                Saveback = g.Sum(m => m.Saveback)
            })
            .ToListAsync(ct);

        return righe.ToDictionary(
            r => new DateOnly(r.Year, r.Month, 1),
            r => new TotaliConto(
                r.Entrate,
                r.Uscite,
                r.TrasferitoIn,
                r.TrasferitoOut,
                r.RoundUpOut,
                deposito ? r.RoundUp : 0,
                deposito ? r.Saveback : 0));
    }

    private IQueryable<Movimento> Movimenti(Conto conto, DateOnly dal, DateOnly al)
    {
        var movimenti = db.Movimenti.AsNoTracking();

        // Il saldo iniziale vale a fine giornata: i movimenti di quel giorno sono già compresi.
        if (conto.DataSaldoIniziale is { } dataSaldo)
            movimenti = movimenti.Where(m => m.Data > dataSaldo);

        if (dal > DateOnly.MinValue)
            movimenti = movimenti.Where(m => m.Data >= dal);

        if (al < DateOnly.MaxValue)
            movimenti = movimenti.Where(m => m.Data <= al);

        // Solo i movimenti che toccano il conto (anche round-up e saveback, per il deposito).
        return conto.Id == Conto.IdDeposito
            ? movimenti.Where(m => m.ContoId == conto.Id || m.ContoDestinazioneId == conto.Id || m.RoundUp > 0 || m.Saveback > 0)
            : movimenti.Where(m => m.ContoId == conto.Id || m.ContoDestinazioneId == conto.Id);
    }
}
