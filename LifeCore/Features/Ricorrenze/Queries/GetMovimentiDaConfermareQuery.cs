using LifeCore.Data;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Ricorrenze.Queries;

/// <summary>
/// Richiede le proposte in attesa di conferma, dalla più vecchia.
/// </summary>
public record GetMovimentiDaConfermareQuery : IRequest<List<MovimentoDaConfermareDto>>;

/// <summary>
/// Proposta di movimento generata da una ricorrenza non automatica.
/// </summary>
public record MovimentoDaConfermareDto(
    int Id,
    int RicorrenzaId,
    DateOnly Data,
    TipoMovimento Tipo,
    decimal Importo,
    string Descrizione,
    string Categoria,
    bool ApplicaRoundUp,
    bool ApplicaSaveback);

/// <summary>
/// Gestisce il recupero delle proposte.
/// </summary>
public class GetMovimentiDaConfermareHandler(AppDbContext db)
    : IRequestHandler<GetMovimentiDaConfermareQuery, List<MovimentoDaConfermareDto>>
{
    public Task<List<MovimentoDaConfermareDto>> Handle(
        GetMovimentiDaConfermareQuery query,
        CancellationToken ct)
    {
        return db.MovimentiDaConfermare
            .AsNoTracking()
            .OrderBy(m => m.Data)
            .ThenBy(m => m.Id)
            .Select(m => new MovimentoDaConfermareDto(
                m.Id,
                m.RicorrenzaId,
                m.Data,
                m.Tipo,
                m.Importo,
                m.Descrizione,
                m.Categoria != null ? m.Categoria.Nome : string.Empty,
                m.ApplicaRoundUp,
                m.ApplicaSaveback))
            .ToListAsync(ct);
    }
}
