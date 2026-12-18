using LifeCore.Data;
using LifeCore.Features.FattureLuce.Enums;
using MediatR;

namespace LifeCore.Features.FattureLuce.Commands;

/// <summary>
/// Dati necessari per modificare una fattura della luce.
/// L'identificativo della fattura viene specificato nell'URL della richiesta.
/// </summary>
/// <param name="Importo">Importo della fattura.</param>
/// <param name="DataEmissione">Data di emissione della fattura.</param>
/// <param name="DataScadenza">Data entro cui deve essere effettuato il pagamento.</param>
/// <param name="Pagata">Indica se la fattura risulta già pagata.</param>
/// <param name="Note">Eventuali note associate alla fattura.</param>
/// <param name="MeseRiferimento">Mese a cui si riferisce la fattura, nel formato AAAA/MM.</param>
public record ModificaFatturaLuceRequest(
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note,
    string MeseRiferimento,
    TipoFattura Tipo) : IRequest<bool>;

/// <summary>
/// Richiede la modifica di una fattura della luce.
/// </summary>
/// <param name="Id">Identificativo della fattura da modificare.</param>
/// <param name="Importo">Importo della fattura.</param>
/// <param name="DataEmissione">Data di emissione della fattura.</param>
/// <param name="DataScadenza">Data entro cui deve essere effettuato il pagamento.</param>
/// <param name="Pagata">Indica se la fattura risulta già pagata.</param>
/// <param name="Note">Eventuali note associate alla fattura.</param>
/// <param name="MeseRiferimento">Mese a cui si riferisce la fattura, nel formato AAAA/MM.</param>
public record ModificaFatturaCommand(
    int Id,
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note,
    string MeseRiferimento,
    TipoFattura Tipo) : IRequest<bool>;

/// <summary>
/// Gestisce la modifica di una fattura della luce.
/// </summary>
public class ModificaFatturaLuceHandler(AppDbContext db)
    : IRequestHandler<ModificaFatturaCommand, bool>
{
    /// <summary>
    /// Modifica e salva i dati della fattura indicata dalla richiesta.
    /// </summary>
    /// <param name="cmd">Dati della fattura da modificare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>
    /// <see langword="true"/> se la fattura è stata trovata e modificata;
    /// <see langword="false"/> se la fattura non esiste.
    /// </returns>
    public async Task<bool> Handle(
        ModificaFatturaCommand cmd,
        CancellationToken ct)
    {
        var fattura = await db.Fatture.FindAsync([cmd.Id], ct);

        if (fattura is null)
            return false;

        fattura.Importo = cmd.Importo;
        fattura.DataEmissione = cmd.DataEmissione;
        fattura.DataScadenza = cmd.DataScadenza;
        fattura.Pagata = cmd.Pagata;
        fattura.Note = cmd.Note;
        fattura.MeseRiferimento = cmd.MeseRiferimento;
        fattura.Tipo = cmd.Tipo;

        await db.SaveChangesAsync(ct);

        return true;
    }
}