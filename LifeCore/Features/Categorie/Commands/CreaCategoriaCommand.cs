using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;

namespace LifeCore.Features.Categorie.Commands;

/// <summary>
/// Richiede la creazione di una nuova categoria.
/// </summary>
/// <param name="Nome">Nome della categoria.</param>
/// <param name="Tipo">Tipo di movimento a cui si applica.</param>
public record CreaCategoriaCommand(string Nome, TipoMovimento Tipo)
    : IRequest<int>;

/// <summary>
/// Gestisce la creazione di una categoria.
/// </summary>
public class CreaCategoriaHandler(AppDbContext db)
    : IRequestHandler<CreaCategoriaCommand, int>
{
    public async Task<int> Handle(
        CreaCategoriaCommand cmd,
        CancellationToken ct)
    {
        Categoria categoria = new()
        {
            Nome = cmd.Nome.Trim(),
            Tipo = cmd.Tipo
        };

        db.Categorie.Add(categoria);
        await db.SaveChangesAsync(ct);

        return categoria.Id;
    }
}
