using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.FattureLuce.Commands;

/// <summary>
/// Esito dell'operazione di pagamento di una fattura della luce.
/// </summary>
public enum PagaFatturaEsito
{
    /// <summary>
    /// La fattura è stata segnata come pagata.
    /// </summary>
    Pagata,

    /// <summary>
    /// La fattura richiesta non è stata trovata.
    /// </summary>
    NonTrovata,

    /// <summary>
    /// La fattura risultava già pagata.
    /// </summary>
    GiaPagata
}

/// <summary>
/// Richiede il pagamento di una fattura della luce.
/// </summary>
/// <param name="Id">Identificativo della fattura da pagare.</param>
public record PagaFatturaCommand(int Id)
    : IRequest<PagaFatturaEsito>;

/// <summary>
/// Gestisce il pagamento di una fattura della luce.
/// </summary>
public class PagaFatturaLuceHandler(AppDbContext db, TimeProvider timeProvider)
    : IRequestHandler<PagaFatturaCommand, PagaFatturaEsito>
{
    /// <summary>
    /// Segna la fattura indicata come pagata e registra l'uscita
    /// corrispondente sul conto, con la data del pagamento.
    /// </summary>
    /// <param name="cmd">Richiesta contenente l'identificativo della fattura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>
    /// L'esito dell'operazione, indicando se la fattura è stata pagata,
    /// non è stata trovata oppure risultava già pagata.
    /// </returns>
    public async Task<PagaFatturaEsito> Handle(
        PagaFatturaCommand cmd,
        CancellationToken ct)
    {
        var fattura = await db.Fatture.FindAsync([cmd.Id], ct);

        if (fattura is null)
            return PagaFatturaEsito.NonTrovata;

        if (fattura.Pagata)
            return PagaFatturaEsito.GiaPagata;

        fattura.Pagata = true;

        // Una fattura rimessa "da pagare" e poi ripagata
        // ha già il suo movimento: non lo duplichiamo.
        var haMovimento = await db.Movimenti
            .AnyAsync(m => m.FatturaId == fattura.Id, ct);

        if (!haMovimento)
        {
            db.Movimenti.Add(new Movimento
            {
                Tipo = TipoMovimento.Uscita,
                Data = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime),
                Importo = fattura.Importo,
                Descrizione = $"Fattura {fattura.Tipo} {fattura.MeseRiferimento}",
                CategoriaId = Categoria.IdBollette,
                Origine = OrigineMovimento.Fattura,
                FatturaId = fattura.Id
            });
        }

        await db.SaveChangesAsync(ct);

        return PagaFatturaEsito.Pagata;
    }
}