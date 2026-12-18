using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Imposta il saldo da cui parte un conto.
/// </summary>
/// <param name="SaldoIniziale">Saldo iniziale; può essere negativo (conto in rosso).</param>
/// <param name="ContoId">Conto; di default quello principale.</param>
/// <param name="Data">
/// Data a cui si riferisce il saldo: i movimenti precedenti non contano, perché già compresi.
/// Utile per il deposito ETF, partendo dal capitale versato letto oggi nell'app della banca.
/// <see langword="null"/>: contano tutti i movimenti.
/// </param>
public record ImpostaSaldoInizialeCommand(
    decimal SaldoIniziale,
    int ContoId = Conto.IdPrincipale,
    DateOnly? Data = null) : IRequest;

/// <summary>
/// Gestisce l'impostazione del saldo iniziale di un conto.
/// </summary>
public class ImpostaSaldoInizialeHandler(AppDbContext db)
    : IRequestHandler<ImpostaSaldoInizialeCommand>
{
    /// <summary>
    /// Aggiorna saldo iniziale e data; se manca il conto principale lo ricrea.
    /// </summary>
    public async Task Handle(
        ImpostaSaldoInizialeCommand cmd,
        CancellationToken ct)
    {
        var conto = await db.Conti.FindAsync([cmd.ContoId], ct);

        if (conto is null)
        {
            if (cmd.ContoId != Conto.IdPrincipale)
                throw new InvalidOperationException("Il conto non esiste.");

            conto = new Conto
            {
                Id = Conto.IdPrincipale,
                Nome = "Conto principale"
            };

            db.Conti.Add(conto);
        }

        conto.SaldoIniziale = cmd.SaldoIniziale;
        conto.DataSaldoIniziale = cmd.Data;

        await db.SaveChangesAsync(ct);
    }
}
