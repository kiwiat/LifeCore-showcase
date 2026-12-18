using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Enums;
using MediatR;

namespace LifeCore.Features.FattureLuce.Commands;

/// <summary>
/// Richiede la creazione di una nuova fattura della luce.
/// </summary>
/// <param name="MeseRiferimento">Mese a cui si riferisce la fattura, nel formato AAAA/MM.</param>
/// <param name="Importo">Importo della fattura.</param>
/// <param name="DataEmissione">Data di emissione della fattura.</param>
/// <param name="DataScadenza">Data entro cui deve essere effettuato il pagamento.</param>
/// <param name="Pagata">Indica se la fattura risulta già pagata.</param>
/// <param name="Note">Eventuali note associate alla fattura.</param>
public record CreaFatturaCommand(
    string MeseRiferimento,
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note,
    TipoFattura Tipo) : IRequest<int>;

/// <summary>
/// Gestisce la creazione di una nuova fattura.
/// </summary>
public class CreaFatturaHandler(AppDbContext db)
    : IRequestHandler<CreaFatturaCommand, int>
{
    /// <summary>
    /// Crea e salva una nuova fattura nel database.
    /// </summary>
    /// <param name="cmd">Dati della fattura da creare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>L'identificativo della fattura appena creata.</returns>
    public async Task<int> Handle(
        CreaFatturaCommand cmd,
        CancellationToken ct)
    {
        Fattura fattura = new()
        {
            Tipo = cmd.Tipo,
            Importo = cmd.Importo,
            DataEmissione = cmd.DataEmissione,
            DataScadenza = cmd.DataScadenza,
            Pagata = cmd.Pagata,
            Note = cmd.Note,
            MeseRiferimento = cmd.MeseRiferimento
        };

        db.Fatture.Add(fattura);
        await db.SaveChangesAsync(ct);

        return fattura.Id;
    }
}