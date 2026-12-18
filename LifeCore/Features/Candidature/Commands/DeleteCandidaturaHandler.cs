using LifeCore.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Commands;

/// <summary>
/// Richiede l'eliminazione di una candidatura.
/// </summary>
/// <param name="Id">Identificativo della candidatura.</param>
public record DeleteCandidaturaCommand(
    int Id) : IRequest<bool>;

/// <summary>
/// Gestisce l'eliminazione di una candidatura.
/// </summary>
public class DeleteCandidaturaHandler(
    AppDbContext db)
    : IRequestHandler<DeleteCandidaturaCommand, bool>
{
    /// <summary>
    /// Elimina una candidatura esistente.
    /// </summary>
    /// <param name="command">Identificativo della candidatura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>
    /// <see langword="true"/> se la candidatura è stata eliminata;
    /// <see langword="false"/> se non è stata trovata.
    /// </returns>
    public async Task<bool> Handle(
        DeleteCandidaturaCommand command,
        CancellationToken ct)
    {
        var candidatura = await db.Candidatura
            .FirstOrDefaultAsync(
                c => c.Id == command.Id,
                ct);

        if (candidatura is null)
        {
            return false;
        }

        db.Candidatura.Remove(candidatura);

        await db.SaveChangesAsync(ct);

        return true;
    }
}