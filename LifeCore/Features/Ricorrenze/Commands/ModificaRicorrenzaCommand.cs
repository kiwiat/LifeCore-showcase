using LifeCore.Data;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Services;
using MediatR;

namespace LifeCore.Features.Ricorrenze.Commands;

/// <summary>
/// Richiede la modifica di una ricorrenza. Vale solo per le scadenze future:
/// i movimenti già registrati e le proposte già create non cambiano.
/// </summary>
/// <remarks>
/// Tipo, frequenza e data di inizio non sono modificabili:
/// per spostare il giorno si elimina la ricorrenza e se ne crea una nuova.
/// </remarks>
/// <param name="Id">Identificativo della ricorrenza (preso dalla route).</param>
/// <param name="Descrizione">Descrizione dei movimenti generati.</param>
/// <param name="Importo">Importo delle prossime scadenze.</param>
/// <param name="CategoriaId">Categoria, dello stesso tipo della ricorrenza.</param>
/// <param name="Note">Note copiate nei movimenti generati.</param>
/// <param name="NumeroOccorrenze">Numero totale di scadenze.</param>
/// <param name="DataFine">Ultima data utile.</param>
/// <param name="Automatica">Registra da sola i movimenti invece di proporli.</param>
/// <param name="ApplicaRoundUp">I prossimi movimenti generati hanno il round-up (solo uscite).</param>
/// <param name="ApplicaSaveback">I prossimi movimenti generati hanno il saveback (solo uscite).</param>
public record ModificaRicorrenzaCommand(
    int Id,
    string Descrizione,
    decimal Importo,
    int CategoriaId,
    string? Note,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    bool ApplicaRoundUp = false,
    bool ApplicaSaveback = false) : IRequest<bool>;

/// <summary>
/// Gestisce la modifica di una ricorrenza.
/// </summary>
public class ModificaRicorrenzaHandler(AppDbContext db, RicorrenzeService ricorrenzeService)
    : IRequestHandler<ModificaRicorrenzaCommand, bool>
{
    /// <summary>
    /// Aggiorna la ricorrenza e rielabora le scadenze: allungare una ricorrenza
    /// conclusa (es. da 10 a 12 rate) la riattiva.
    /// </summary>
    /// <returns><see langword="false"/> se la ricorrenza non esiste.</returns>
    public async Task<bool> Handle(ModificaRicorrenzaCommand cmd, CancellationToken ct)
    {
        var ricorrenza = await db.Ricorrenze.FindAsync([cmd.Id], ct);

        if (ricorrenza is null)
            return false;

        ricorrenza.Descrizione = cmd.Descrizione.Trim();
        ricorrenza.Importo = cmd.Importo;
        ricorrenza.CategoriaId = cmd.CategoriaId;
        ricorrenza.Note = cmd.Note;
        ricorrenza.NumeroOccorrenze = cmd.NumeroOccorrenze;
        ricorrenza.DataFine = cmd.DataFine;
        ricorrenza.Automatica = cmd.Automatica;
        ricorrenza.ApplicaRoundUp = cmd.ApplicaRoundUp && ricorrenza.Tipo == TipoMovimento.Uscita;
        ricorrenza.ApplicaSaveback = cmd.ApplicaSaveback && ricorrenza.Tipo == TipoMovimento.Uscita;

        await ricorrenzeService.GeneraAsync(ricorrenza, ct);

        return true;
    }
}
