using LifeCore.Data;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Categorie.Queries;

/// <summary>
/// Richiede le categorie dei movimenti.
/// </summary>
/// <param name="Tipo">Solo categorie di entrata o di uscita; <see langword="null"/> per tutte.</param>
public record GetCategorieQuery(TipoMovimento? Tipo = null)
    : IRequest<List<CategoriaDto>>;

/// <summary>
/// Dati di una categoria restituiti dall'API.
/// </summary>
public record CategoriaDto(int Id, string Nome, TipoMovimento Tipo);

/// <summary>
/// Gestisce il recupero delle categorie, ordinate per tipo e nome.
/// </summary>
public class GetCategorieHandler(AppDbContext db)
    : IRequestHandler<GetCategorieQuery, List<CategoriaDto>>
{
    public Task<List<CategoriaDto>> Handle(
        GetCategorieQuery query,
        CancellationToken ct)
    {
        var categorie = db.Categorie.AsNoTracking();

        if (query.Tipo.HasValue)
            categorie = categorie.Where(c => c.Tipo == query.Tipo.Value);

        return categorie
            .OrderBy(c => c.Tipo)
            .ThenBy(c => c.Nome)
            .Select(c => new CategoriaDto(c.Id, c.Nome, c.Tipo))
            .ToListAsync(ct);
    }
}
