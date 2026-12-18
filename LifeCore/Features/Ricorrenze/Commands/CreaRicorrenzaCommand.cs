using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Enums;
using LifeCore.Features.Ricorrenze.Services;
using MediatR;

namespace LifeCore.Features.Ricorrenze.Commands;

/// <summary>
/// Richiede la creazione di una ricorrenza.
/// </summary>
/// <param name="Descrizione">Descrizione dei movimenti generati.</param>
/// <param name="Tipo">Entrata o uscita.</param>
/// <param name="Importo">Importo di ogni scadenza.</param>
/// <param name="CategoriaId">Categoria, dello stesso tipo.</param>
/// <param name="Note">Note copiate nei movimenti generati.</param>
/// <param name="Frequenza">Mensile o annuale.</param>
/// <param name="DataInizio">Data della prima scadenza.</param>
/// <param name="NumeroOccorrenze">Numero di scadenze (es. 10 rate), se finisce dopo un numero preciso.</param>
/// <param name="DataFine">Ultima data utile, se finisce in una data precisa.</param>
/// <param name="Automatica">Registra da sola i movimenti invece di proporli.</param>
/// <param name="ApplicaRoundUp">I movimenti generati hanno il round-up (solo uscite).</param>
/// <param name="ApplicaSaveback">I movimenti generati hanno il saveback (solo uscite).</param>
/// <param name="ContoId">Conto dei movimenti; per un trasferimento (es. PAC) quello di partenza.</param>
/// <param name="ContoDestinazioneId">Solo per i trasferimenti: conto di arrivo.</param>
public record CreaRicorrenzaCommand(
    string Descrizione,
    TipoMovimento Tipo,
    decimal Importo,
    int CategoriaId,
    string? Note,
    FrequenzaRicorrenza Frequenza,
    DateOnly DataInizio,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    bool ApplicaRoundUp = false,
    bool ApplicaSaveback = false,
    int ContoId = Conto.IdPrincipale,
    int? ContoDestinazioneId = null) : IRequest<int>, IDatiConti;

/// <summary>
/// Gestisce la creazione di una ricorrenza.
/// </summary>
public class CreaRicorrenzaHandler(AppDbContext db, RicorrenzeService ricorrenzeService)
    : IRequestHandler<CreaRicorrenzaCommand, int>
{
    /// <summary>
    /// Salva la ricorrenza ed elabora subito le scadenze già arrivate,
    /// così una prima scadenza di oggi o del passato compare senza aspettare il job.
    /// </summary>
    public async Task<int> Handle(CreaRicorrenzaCommand cmd, CancellationToken ct)
    {
        Ricorrenza ricorrenza = new()
        {
            Descrizione = cmd.Descrizione.Trim(),
            Tipo = cmd.Tipo,
            Importo = cmd.Importo,
            CategoriaId = cmd.CategoriaId,
            Note = cmd.Note,
            Frequenza = cmd.Frequenza,
            DataInizio = cmd.DataInizio,
            NumeroOccorrenze = cmd.NumeroOccorrenze,
            DataFine = cmd.DataFine,
            Automatica = cmd.Automatica,
            ApplicaRoundUp = cmd.ApplicaRoundUp && cmd.Tipo == TipoMovimento.Uscita,
            ApplicaSaveback = cmd.ApplicaSaveback && cmd.Tipo == TipoMovimento.Uscita,
            ContoId = cmd.ContoId,
            ContoDestinazioneId = cmd.Tipo == TipoMovimento.Trasferimento ? cmd.ContoDestinazioneId : null
        };

        db.Ricorrenze.Add(ricorrenza);
        await db.SaveChangesAsync(ct);

        await ricorrenzeService.GeneraAsync(ricorrenza, ct);

        return ricorrenza.Id;
    }
}
