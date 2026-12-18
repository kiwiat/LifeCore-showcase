using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;

namespace LifeCore.Features.Candidature.Commands;


/// <summary>
/// Richiede la creazione di una nuova candidatura.
/// </summary>
/// <param name="DataCandidatura">Data di invio della candidatura.</param>
/// <param name="Azienda">Azienda alla quale è stata inviata la candidatura.</param>
/// <param name="Ruolo">Ruolo della posizione.</param>
/// <param name="Portale">Da dove arriva: portale, passaparola, sito dell'azienda.</param>
/// <param name="Stato">Stato iniziale della candidatura.</param>
/// <param name="LinkOfferta">Link all'offerta di lavoro.</param>
/// <param name="Note">Eventuali note associate alla candidatura.</param>
/// <param name="Tipo">Assunzione diretta, consulenza o tramite headhunter.</param>
/// <param name="ClienteFinale">Per una consulenza, il cliente dove si andrebbe a lavorare.</param>
/// <param name="Agenzia">Agenzia di recruiting o headhunter, se non è diretta con l'azienda.</param>
/// <param name="Referente">Persona di riferimento.</param>
/// <param name="Sede">Città o indirizzo della sede.</param>
/// <param name="Modalita">In sede, ibrido o remoto.</param>
/// <param name="DistanzaKm">Chilometri da casa alla sede.</param>
/// <param name="RalAnnuncioMin">RAL minima dell'annuncio.</param>
/// <param name="RalAnnuncioMax">RAL massima dell'annuncio.</param>
/// <param name="RalIndicata">RAL che hai indicato tu.</param>
/// <param name="RalProposta">RAL proposta.</param>
/// <param name="Condizioni">Contratto, CCNL, buoni pasto, benefit.</param>
/// <param name="Priorita">Interesse da 1 a 5.</param>
/// <param name="DaAvvisare">Da avvisare se accetti un'altra offerta.</param>
/// <param name="TestoAnnuncio">Testo dell'annuncio.</param>
public record CreateCandidaturaCommand(
    DateOnly DataCandidatura,
    string Azienda,
    string Ruolo,
    string Portale,
    StatoCandidatura Stato,
    string? LinkOfferta,
    string? Note,
    TipoRapporto? Tipo = null,
    string? ClienteFinale = null,
    string? Agenzia = null,
    string? Referente = null,
    string? Sede = null,
    ModalitaLavoro? Modalita = null,
    int? DistanzaKm = null,
    decimal? RalAnnuncioMin = null,
    decimal? RalAnnuncioMax = null,
    decimal? RalIndicata = null,
    decimal? RalProposta = null,
    string? Condizioni = null,
    int? Priorita = null,
    bool DaAvvisare = false,
    string? TestoAnnuncio = null) : IRequest<int>, IDatiCandidatura;

/// <summary>
/// Gestisce la creazione di una candidatura.
/// </summary>
public class CreateCandidaturaHandler(
    AppDbContext db,
    TimeProvider timeProvider)
    : IRequestHandler<CreateCandidaturaCommand, int>
{
    /// <summary>
    /// Crea e salva una nuova candidatura, con la prima voce del diario.
    /// </summary>
    /// <param name="command">Dati della candidatura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Identificativo della candidatura creata.</returns>
    public async Task<int> Handle(
        CreateCandidaturaCommand command,
        CancellationToken ct)
    {
        var candidatura = new Candidatura
        {
            Azienda = command.Azienda,
            Ruolo = command.Ruolo,
            Portale = command.Portale
        };

        DatiCandidatura.Applica(command, candidatura);

        candidatura.Eventi.Add(new EventoCandidatura
        {
            Data = timeProvider.GetLocalNow().DateTime,
            Tipo = TipoEventoCandidatura.CambioStato,
            Testo = $"Candidatura registrata: {StatiCandidatura.Nome(command.Stato)}."
        });

        db.Candidatura.Add(candidatura);

        await db.SaveChangesAsync(ct);

        return candidatura.Id;
    }
}
