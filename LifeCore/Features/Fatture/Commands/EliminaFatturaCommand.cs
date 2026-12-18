using LifeCore.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.FattureLuce.Commands;

/// <summary>
/// Richiede l'eliminazione di una fattura della luce.
/// </summary>
/// <param name="Id">Identificativo della fattura da eliminare.</param>
public record EliminaFatturaCommand(int Id) : IRequest<bool>;

/// <summary>
/// Gestisce l'eliminazione di una fattura della luce.
/// </summary>
public class EliminaFatturaLuceHandler(AppDbContext db)
    : IRequestHandler<EliminaFatturaCommand, bool>
{
    /// <summary>
    /// Elimina la fattura indicata dalla richiesta.
    /// </summary>
    /// <param name="request">Richiesta contenente l'identificativo della fattura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>
    /// <see langword="true"/> se la fattura è stata trovata ed eliminata;
    /// <see langword="false"/> se la fattura non esiste.
    /// </returns>
    public async Task<bool> Handle(
        EliminaFatturaCommand request,
        CancellationToken ct)
    {
        var fattura = await db.Fatture
            .FirstOrDefaultAsync(f => f.Id == request.Id, ct);

        if (fattura is null)
            return false;

        db.Fatture.Remove(fattura);
        await db.SaveChangesAsync(ct);

        return true;
    }
}