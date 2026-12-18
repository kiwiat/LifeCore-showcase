using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Movimenti.Queries;

/// <summary>
/// Richiede una pagina di movimenti, con filtri opzionali.
/// </summary>
/// <param name="Tipo">Solo entrate, uscite o trasferimenti; <see langword="null"/> per tutti.</param>
/// <param name="CategoriaId">Filtra per categoria.</param>
/// <param name="Dal">Data minima (inclusa).</param>
/// <param name="Al">Data massima (inclusa).</param>
/// <param name="Testo">Testo da cercare in descrizione e note.</param>
/// <param name="Pagina">Numero di pagina, a partire da 1.</param>
/// <param name="DimensionePagina">Movimenti per pagina (massimo 100).</param>
public record GetMovimentiQuery(
    TipoMovimento? Tipo = null,
    int? CategoriaId = null,
    DateOnly? Dal = null,
    DateOnly? Al = null,
    string? Testo = null,
    int Pagina = 1,
    int DimensionePagina = 25,
    int? ContoId = null)
    : IRequest<MovimentiPaginatiDto>;

/// <summary>
/// Dati di un movimento restituiti dall'API.
/// </summary>
public record MovimentoDto(
    int Id,
    TipoMovimento Tipo,
    DateOnly Data,
    decimal Importo,
    string Descrizione,
    int CategoriaId,
    string Categoria,
    string? Note,
    OrigineMovimento Origine,
    int? FatturaId,
    bool ApplicaRoundUp,
    decimal RoundUp,
    bool ApplicaSaveback,
    decimal Saveback,
    int ContoId,
    string Conto,
    int? ContoDestinazioneId,
    string? ContoDestinazione);

/// <summary>
/// Pagina di movimenti con i totali calcolati su tutti i movimenti filtrati,
/// non solo su quelli della pagina.
/// </summary>
/// <param name="Elementi">Movimenti della pagina richiesta.</param>
/// <param name="TotaleElementi">Numero di movimenti che soddisfano i filtri.</param>
/// <param name="TotaleEntrate">Somma delle entrate filtrate.</param>
/// <param name="TotaleUscite">Somma delle uscite filtrate.</param>
/// <param name="TotaleRoundUp">Somma dei round-up delle uscite filtrate.</param>
/// <param name="TotaleTrasferimenti">Somma dei trasferimenti filtrati.</param>
/// <param name="TotaleSaveback">Somma dei saveback delle uscite filtrate.</param>
public record MovimentiPaginatiDto(
    List<MovimentoDto> Elementi,
    int TotaleElementi,
    decimal TotaleEntrate,
    decimal TotaleUscite,
    decimal TotaleRoundUp,
    decimal TotaleTrasferimenti = 0,
    decimal TotaleSaveback = 0);

/// <summary>
/// Gestisce il recupero paginato dei movimenti.
/// </summary>
public class GetMovimentiHandler(AppDbContext db)
    : IRequestHandler<GetMovimentiQuery, MovimentiPaginatiDto>
{
    /// <summary>
    /// Applica i filtri, calcola i totali e restituisce la pagina richiesta,
    /// ordinata dal movimento più recente.
    /// </summary>
    public async Task<MovimentiPaginatiDto> Handle(
        GetMovimentiQuery query,
        CancellationToken ct)
    {
        IQueryable<Movimento> movimenti = db.Movimenti.AsNoTracking();

        if (query.Tipo.HasValue)
            movimenti = movimenti.Where(m => m.Tipo == query.Tipo.Value);

        if (query.ContoId is { } contoId)
            movimenti = movimenti.Where(m => m.ContoId == contoId || m.ContoDestinazioneId == contoId);

        if (query.CategoriaId.HasValue)
            movimenti = movimenti.Where(m => m.CategoriaId == query.CategoriaId.Value);

        if (query.Dal.HasValue)
            movimenti = movimenti.Where(m => m.Data >= query.Dal.Value);

        if (query.Al.HasValue)
            movimenti = movimenti.Where(m => m.Data <= query.Al.Value);

        if (!string.IsNullOrWhiteSpace(query.Testo))
        {
            var testo = query.Testo.Trim();

            movimenti = movimenti.Where(m =>
                m.Descrizione.Contains(testo) ||
                (m.Note != null && m.Note.Contains(testo)));
        }

        var totali = await movimenti
            .GroupBy(m => m.Tipo)
            .Select(g => new
            {
                Tipo = g.Key,
                Numero = g.Count(),
                Totale = g.Sum(m => m.Importo),
                RoundUp = g.Sum(m => m.RoundUp),
                Saveback = g.Sum(m => m.Saveback)
            })
            .ToListAsync(ct);

        var elementi = await movimenti
            .OrderByDescending(m => m.Data)
            .ThenByDescending(m => m.Id)
            .Skip((query.Pagina - 1) * query.DimensionePagina)
            .Take(query.DimensionePagina)
            .Select(m => new MovimentoDto(
                m.Id,
                m.Tipo,
                m.Data,
                m.Importo,
                m.Descrizione,
                m.CategoriaId,
                m.Categoria != null ? m.Categoria.Nome : string.Empty,
                m.Note,
                m.Origine,
                m.FatturaId,
                m.ApplicaRoundUp,
                m.RoundUp,
                m.ApplicaSaveback,
                m.Saveback,
                m.ContoId,
                m.Conto != null ? m.Conto.Nome : string.Empty,
                m.ContoDestinazioneId,
                m.ContoDestinazione != null ? m.ContoDestinazione.Nome : null))
            .ToListAsync(ct);

        return new MovimentiPaginatiDto(
            elementi,
            totali.Sum(t => t.Numero),
            totali.Where(t => t.Tipo == TipoMovimento.Entrata).Sum(t => t.Totale),
            totali.Where(t => t.Tipo == TipoMovimento.Uscita).Sum(t => t.Totale),
            totali.Sum(t => t.RoundUp),
            totali.Where(t => t.Tipo == TipoMovimento.Trasferimento).Sum(t => t.Totale),
            totali.Sum(t => t.Saveback));
    }
}
