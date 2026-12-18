using LifeCore.Data;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Ricorrenze.Queries;

/// <summary>
/// Richiede tutte le ricorrenze, attive prima e poi per prossima scadenza.
/// </summary>
public record GetRicorrenzeQuery : IRequest<List<RicorrenzaDto>>;

/// <summary>
/// Dati di una ricorrenza restituiti dall'API.
/// </summary>
/// <param name="ProssimaData">Prossima scadenza; <see langword="null"/> se conclusa.</param>
public record RicorrenzaDto(
    int Id,
    string Descrizione,
    TipoMovimento Tipo,
    decimal Importo,
    int CategoriaId,
    string Categoria,
    string? Note,
    FrequenzaRicorrenza Frequenza,
    DateOnly DataInizio,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    int OccorrenzeGenerate,
    bool Attiva,
    DateOnly? ProssimaData,
    bool ApplicaRoundUp,
    bool ApplicaSaveback,
    int ContoId,
    int? ContoDestinazioneId);

/// <summary>
/// Gestisce il recupero delle ricorrenze.
/// </summary>
public class GetRicorrenzeHandler(AppDbContext db)
    : IRequestHandler<GetRicorrenzeQuery, List<RicorrenzaDto>>
{
    public async Task<List<RicorrenzaDto>> Handle(GetRicorrenzeQuery query, CancellationToken ct)
    {
        var ricorrenze = await db.Ricorrenze
            .AsNoTracking()
            .Include(r => r.Categoria)
            .ToListAsync(ct);

        // La prossima scadenza si calcola in memoria: SQL non sa fare AddMonths con l'indice.
        return ricorrenze
            .Select(r => new RicorrenzaDto(
                r.Id,
                r.Descrizione,
                r.Tipo,
                r.Importo,
                r.CategoriaId,
                r.Categoria?.Nome ?? string.Empty,
                r.Note,
                r.Frequenza,
                r.DataInizio,
                r.NumeroOccorrenze,
                r.DataFine,
                r.Automatica,
                r.OccorrenzeGenerate,
                r.Attiva,
                r.Attiva ? r.ProssimaData() : null,
                r.ApplicaRoundUp,
                r.ApplicaSaveback,
                r.ContoId,
                r.ContoDestinazioneId))
            .OrderByDescending(r => r.Attiva)
            .ThenBy(r => r.ProssimaData)
            .ThenBy(r => r.Descrizione)
            .ToList();
    }
}
