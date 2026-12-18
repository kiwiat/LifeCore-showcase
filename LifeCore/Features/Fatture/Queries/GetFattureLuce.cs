using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Fatture.Queries;


/// <summary>
/// Richiede il recupero delle fatture con eventuali filtri e ordinamento.
/// </summary>
/// <param name="Tipo">Filtra le fatture per tipologia.</param>
/// <param name="Pagata">
/// Filtra per stato di pagamento.
/// <see langword="true"/> per le pagate,
/// <see langword="false"/> per quelle da pagare,
/// <see langword="null"/> per entrambe.
/// </param>
/// <param name="MeseRiferimento">
/// Filtra per mese di riferimento nel formato AAAA/MM.
/// </param>
/// <param name="OrdinaPer">Campo utilizzato per l'ordinamento.</param>
/// <param name="Direzione">Direzione dell'ordinamento.</param>
public record GetFattureQuery(
    TipoFattura? Tipo = null,
    bool? Pagata = null,
    string? MeseRiferimento = null,
    OrdinaFatturePer OrdinaPer = OrdinaFatturePer.DataEmissione,
    DirezioneOrdinamento Direzione = DirezioneOrdinamento.Desc)
    : IRequest<List<FatturaDto>>;

/// <summary>
/// Rappresenta i dati di una fattura restituiti dall'API.
/// </summary>
/// <param name="Id">Identificativo della fattura.</param>
/// <param name="Tipo">Tipologia della fattura.</param>
/// <param name="Importo">Importo della fattura.</param>
/// <param name="DataEmissione">Data di emissione della fattura.</param>
/// <param name="DataScadenza">
/// Data entro cui deve essere effettuato il pagamento.
/// </param>
/// <param name="Pagata">Indica se la fattura risulta pagata.</param>
/// <param name="Note">Eventuali note associate alla fattura.</param>
/// <param name="MeseRiferimento">
/// Mese a cui si riferisce la fattura, nel formato AAAA/MM.
/// </param>
public record FatturaDto(
    int Id,
    TipoFattura Tipo,
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note,
    string MeseRiferimento);

/// <summary>
/// Gestisce il recupero delle fatture.
/// </summary>
public class GetFattureHandler(AppDbContext db)
    : IRequestHandler<GetFattureQuery, List<FatturaDto>>
{
    /// <summary>
    /// Recupera le fatture applicando i filtri e l'ordinamento richiesti.
    /// </summary>
    /// <param name="query">Filtri e ordinamento da applicare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Elenco delle fatture filtrate e ordinate.</returns>
    public Task<List<FatturaDto>> Handle(
        GetFattureQuery query,
        CancellationToken ct)
    {
        IQueryable<Fattura> fatture = db.Fatture
            .AsNoTracking();

        if (query.Tipo.HasValue)
        {
            fatture = fatture.Where(f => f.Tipo == query.Tipo.Value);
        }

        if (query.Pagata.HasValue)
        {
            fatture = fatture.Where(f => f.Pagata == query.Pagata.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.MeseRiferimento))
        {
            fatture = fatture.Where(
                f => f.MeseRiferimento == query.MeseRiferimento);
        }

        fatture = ApplicaOrdinamento(
            fatture,
            query.OrdinaPer,
            query.Direzione);

        return fatture
            .Select(f => new FatturaDto(
                f.Id,
                f.Tipo,
                f.Importo,
                f.DataEmissione,
                f.DataScadenza,
                f.Pagata,
                f.Note,
                f.MeseRiferimento))
            .ToListAsync(ct);
    }

    /// <summary>
    /// Applica il criterio di ordinamento richiesto alla query.
    /// </summary>
    /// <param name="fatture">Query delle fatture da ordinare.</param>
    /// <param name="ordinaPer">Campo utilizzato per l'ordinamento.</param>
    /// <param name="direzione">Direzione dell'ordinamento.</param>
    /// <returns>Query delle fatture ordinata.</returns>
    private static IQueryable<Fattura> ApplicaOrdinamento(
        IQueryable<Fattura> fatture,
        OrdinaFatturePer ordinaPer,
        DirezioneOrdinamento direzione)
    {
        return (ordinaPer, direzione) switch
        {
            (OrdinaFatturePer.DataEmissione, DirezioneOrdinamento.Asc) =>
                fatture.OrderBy(f => f.DataEmissione),

            (OrdinaFatturePer.DataEmissione, DirezioneOrdinamento.Desc) =>
                fatture.OrderByDescending(f => f.DataEmissione),

            (OrdinaFatturePer.DataScadenza, DirezioneOrdinamento.Asc) =>
                fatture.OrderBy(f => f.DataScadenza),

            (OrdinaFatturePer.DataScadenza, DirezioneOrdinamento.Desc) =>
                fatture.OrderByDescending(f => f.DataScadenza),

            (OrdinaFatturePer.Importo, DirezioneOrdinamento.Asc) =>
                fatture.OrderBy(f => f.Importo),

            (OrdinaFatturePer.Importo, DirezioneOrdinamento.Desc) =>
                fatture.OrderByDescending(f => f.Importo),

            (OrdinaFatturePer.MeseRiferimento, DirezioneOrdinamento.Asc) =>
                fatture.OrderBy(f => f.MeseRiferimento),

            (OrdinaFatturePer.MeseRiferimento, DirezioneOrdinamento.Desc) =>
                fatture.OrderByDescending(f => f.MeseRiferimento),

            _ => fatture.OrderByDescending(f => f.DataEmissione)
        };
    }
}