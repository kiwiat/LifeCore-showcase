using LifeCore.Data;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Statistiche.Queries;

/// <summary>
/// Richiede il quadro di tutte le uscite registrate fino a oggi.
/// </summary>
public record GetQuadroSpeseQuery : IRequest<QuadroSpeseDto>;

/// <summary>
/// Tutte le uscite registrate, per categoria e per mese.
/// </summary>
/// <param name="Dal">Data della prima uscita; <see langword="null"/> se non ce ne sono.</param>
/// <param name="Al">Giorno a cui è aggiornato il quadro (oggi).</param>
/// <param name="Categorie">Dalla più alla meno costosa.</param>
/// <param name="Mesi">In ordine di data, compresi quelli senza uscite.</param>
public record QuadroSpeseDto(
    DateOnly? Dal,
    DateOnly Al,
    int Numero,
    decimal Totale,
    List<TotaleCategoriaDto> Categorie,
    List<TotaleMeseDto> Mesi);

/// <summary>
/// Totale delle uscite di una categoria.
/// </summary>
public record TotaleCategoriaDto(string Nome, decimal Totale);

/// <summary>
/// Totale delle uscite di un mese.
/// </summary>
public record TotaleMeseDto(int Anno, int Mese, decimal Totale);

/// <summary>
/// Somma le uscite. I trasferimenti verso il deposito e i round-up non sono spese, come nelle statistiche del mese.
/// </summary>
public class GetQuadroSpeseHandler(AppDbContext db, TimeProvider timeProvider)
    : IRequestHandler<GetQuadroSpeseQuery, QuadroSpeseDto>
{
    /// <summary>
    /// Calcola i totali; le somme le fa SQL Server, raggruppando per categoria e mese.
    /// </summary>
    public async Task<QuadroSpeseDto> Handle(GetQuadroSpeseQuery query, CancellationToken ct)
    {
        var oggi = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        var gruppi = await db.Movimenti
            .AsNoTracking()
            .Where(m => m.Tipo == TipoMovimento.Uscita && m.Data <= oggi)
            .GroupBy(m => new { m.Data.Year, m.Data.Month, m.CategoriaId })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.CategoriaId,
                Totale = g.Sum(m => m.Importo),
                Numero = g.Count(),
                Prima = g.Min(m => m.Data)
            })
            .ToListAsync(ct);

        if (gruppi.Count == 0)
            return new QuadroSpeseDto(null, oggi, 0, 0, [], []);

        var nomi = await db.Categorie
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Nome, ct);

        var categorie = gruppi
            .GroupBy(g => g.CategoriaId)
            .Select(g => new TotaleCategoriaDto(nomi[g.Key], g.Sum(x => x.Totale)))
            .OrderByDescending(c => c.Totale)
            .ThenBy(c => c.Nome)
            .ToList();

        var perMese = gruppi
            .GroupBy(g => new DateOnly(g.Year, g.Month, 1))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Totale));

        List<TotaleMeseDto> mesi = [];

        for (var mese = perMese.Keys.Min(); mese <= oggi; mese = mese.AddMonths(1))
            mesi.Add(new TotaleMeseDto(mese.Year, mese.Month, perMese.GetValueOrDefault(mese)));

        return new QuadroSpeseDto(
            gruppi.Min(g => g.Prima),
            oggi,
            gruppi.Sum(g => g.Numero),
            gruppi.Sum(g => g.Totale),
            categorie,
            mesi);
    }
}
