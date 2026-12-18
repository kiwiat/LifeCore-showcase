using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Richiede la registrazione di una nuova entrata o uscita.
/// </summary>
/// <param name="Tipo">Entrata o uscita.</param>
/// <param name="Data">Data del movimento.</param>
/// <param name="Importo">Importo, sempre positivo.</param>
/// <param name="Descrizione">Breve descrizione (es. "Spesa Esselunga").</param>
/// <param name="CategoriaId">Categoria del movimento, dello stesso tipo.</param>
/// <param name="Note">Eventuali note.</param>
/// <param name="ApplicaRoundUp">Pagamento con round-up (solo uscite).</param>
/// <param name="ApplicaSaveback">Pagamento con saveback (solo uscite).</param>
/// <param name="ContoId">Conto del movimento; per un trasferimento, quello di partenza.</param>
/// <param name="ContoDestinazioneId">Solo per i trasferimenti: conto di arrivo.</param>
public record CreaMovimentoCommand(
    TipoMovimento Tipo,
    DateOnly Data,
    decimal Importo,
    string Descrizione,
    int CategoriaId,
    string? Note,
    bool ApplicaRoundUp = false,
    bool ApplicaSaveback = false,
    int ContoId = Conto.IdPrincipale,
    int? ContoDestinazioneId = null) : IRequest<int>, IDatiMovimento;

/// <summary>
/// Gestisce la creazione di un movimento manuale.
/// </summary>
public class CreaMovimentoHandler(AppDbContext db)
    : IRequestHandler<CreaMovimentoCommand, int>
{
    /// <summary>
    /// Salva il nuovo movimento sul conto principale.
    /// </summary>
    /// <param name="cmd">Dati del movimento.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>L'identificativo del movimento creato.</returns>
    public async Task<int> Handle(
        CreaMovimentoCommand cmd,
        CancellationToken ct)
    {
        Movimento movimento = new()
        {
            Tipo = cmd.Tipo,
            Data = cmd.Data,
            Importo = cmd.Importo,
            Descrizione = cmd.Descrizione.Trim(),
            CategoriaId = cmd.CategoriaId,
            Note = cmd.Note,
            Origine = OrigineMovimento.Manuale,
            ContoId = cmd.ContoId,
            ContoDestinazioneId = cmd.Tipo == TipoMovimento.Trasferimento ? cmd.ContoDestinazioneId : null
        };

        movimento.ImpostaPagamentoCarta(cmd.ApplicaRoundUp, cmd.ApplicaSaveback);

        db.Movimenti.Add(movimento);
        await db.SaveChangesAsync(ct);

        return movimento.Id;
    }
}
