using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Richiede la modifica di un movimento esistente.
/// </summary>
/// <param name="Id">Identificativo del movimento (preso dalla route).</param>
/// <param name="Tipo">Entrata o uscita.</param>
/// <param name="Data">Data del movimento.</param>
/// <param name="Importo">Importo, sempre positivo.</param>
/// <param name="Descrizione">Breve descrizione.</param>
/// <param name="CategoriaId">Categoria del movimento, dello stesso tipo.</param>
/// <param name="Note">Eventuali note.</param>
/// <param name="ApplicaRoundUp">Pagamento con round-up (solo uscite).</param>
/// <param name="ApplicaSaveback">Pagamento con saveback (solo uscite).</param>
/// <param name="ContoId">Conto del movimento; per un trasferimento, quello di partenza.</param>
/// <param name="ContoDestinazioneId">Solo per i trasferimenti: conto di arrivo.</param>
public record ModificaMovimentoCommand(
    int Id,
    TipoMovimento Tipo,
    DateOnly Data,
    decimal Importo,
    string Descrizione,
    int CategoriaId,
    string? Note,
    bool ApplicaRoundUp = false,
    bool ApplicaSaveback = false,
    int ContoId = Conto.IdPrincipale,
    int? ContoDestinazioneId = null) : IRequest<bool>, IDatiMovimento;

/// <summary>
/// Gestisce la modifica di un movimento.
/// </summary>
public class ModificaMovimentoHandler(AppDbContext db)
    : IRequestHandler<ModificaMovimentoCommand, bool>
{
    /// <summary>
    /// Aggiorna il movimento indicato.
    /// L'origine e l'eventuale fattura collegata non cambiano.
    /// </summary>
    /// <param name="cmd">Nuovi dati del movimento.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns><see langword="false"/> se il movimento non esiste.</returns>
    public async Task<bool> Handle(
        ModificaMovimentoCommand cmd,
        CancellationToken ct)
    {
        var movimento = await db.Movimenti.FindAsync([cmd.Id], ct);

        if (movimento is null)
            return false;

        movimento.Tipo = cmd.Tipo;
        movimento.Data = cmd.Data;
        movimento.Importo = cmd.Importo;
        movimento.Descrizione = cmd.Descrizione.Trim();
        movimento.CategoriaId = cmd.CategoriaId;
        movimento.Note = cmd.Note;

        movimento.ContoId = cmd.ContoId;
        movimento.ContoDestinazioneId = cmd.Tipo == TipoMovimento.Trasferimento ? cmd.ContoDestinazioneId : null;

        // Ricalcolati: l'importo o il tipo possono essere cambiati.
        movimento.ImpostaPagamentoCarta(cmd.ApplicaRoundUp, cmd.ApplicaSaveback);

        await db.SaveChangesAsync(ct);

        return true;
    }
}
