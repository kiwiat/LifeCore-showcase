using LifeCore.Data;
using MediatR;

namespace LifeCore.Features.Ricorrenze.Commands;

/// <summary>
/// Richiede l'eliminazione di una ricorrenza.
/// </summary>
/// <param name="Id">Identificativo della ricorrenza.</param>
public record EliminaRicorrenzaCommand(int Id) : IRequest<bool>;

/// <summary>
/// Gestisce l'eliminazione di una ricorrenza.
/// </summary>
public class EliminaRicorrenzaHandler(AppDbContext db)
    : IRequestHandler<EliminaRicorrenzaCommand, bool>
{
    /// <summary>
    /// Elimina la ricorrenza e le sue proposte in attesa.
    /// I movimenti già registrati restano, senza collegamento.
    /// </summary>
    /// <returns><see langword="false"/> se la ricorrenza non esiste.</returns>
    public async Task<bool> Handle(EliminaRicorrenzaCommand cmd, CancellationToken ct)
    {
        var ricorrenza = await db.Ricorrenze.FindAsync([cmd.Id], ct);

        if (ricorrenza is null)
            return false;

        db.Ricorrenze.Remove(ricorrenza);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
