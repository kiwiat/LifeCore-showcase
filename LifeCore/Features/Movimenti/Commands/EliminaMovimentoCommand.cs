using LifeCore.Data;
using MediatR;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Richiede l'eliminazione di un movimento.
/// </summary>
/// <param name="Id">Identificativo del movimento.</param>
public record EliminaMovimentoCommand(int Id) : IRequest<bool>;

/// <summary>
/// Gestisce l'eliminazione di un movimento.
/// </summary>
public class EliminaMovimentoHandler(AppDbContext db)
    : IRequestHandler<EliminaMovimentoCommand, bool>
{
    /// <summary>
    /// Elimina il movimento indicato.
    /// Un'eventuale fattura collegata resta pagata.
    /// </summary>
    /// <param name="cmd">Richiesta con l'identificativo del movimento.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns><see langword="false"/> se il movimento non esiste.</returns>
    public async Task<bool> Handle(
        EliminaMovimentoCommand cmd,
        CancellationToken ct)
    {
        var movimento = await db.Movimenti.FindAsync([cmd.Id], ct);

        if (movimento is null)
            return false;

        db.Movimenti.Remove(movimento);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
