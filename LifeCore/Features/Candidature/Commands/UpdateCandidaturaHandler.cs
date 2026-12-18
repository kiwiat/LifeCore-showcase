using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Commands;

/// <summary>
/// Richiede la modifica di una candidatura esistente.
/// </summary>
/// <param name="Id">Identificativo della candidatura.</param>
/// <param name="DataCandidatura">Data di invio della candidatura.</param>
/// <param name="Azienda">Azienda alla quale è stata inviata la candidatura.</param>
/// <param name="Ruolo">Ruolo della posizione.</param>
/// <param name="Portale">Da dove arriva: portale, passaparola, sito dell'azienda.</param>
/// <param name="Stato">Stato corrente della candidatura.</param>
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
public record UpdateCandidaturaCommand(
    int Id,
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
    string? TestoAnnuncio = null) : IRequest<bool>, IDatiCandidatura;

/// <summary>
/// Gestisce la modifica di una candidatura.
/// </summary>
public class UpdateCandidaturaHandler(
    AppDbContext db,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateCandidaturaCommand, bool>
{
    /// <summary>
    /// Modifica una candidatura esistente; se cambia lo stato lo registra nel diario.
    /// </summary>
    /// <param name="command">Dati aggiornati della candidatura.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>
    /// <see langword="true"/> se la candidatura è stata modificata;
    /// <see langword="false"/> se non è stata trovata.
    /// </returns>
    public async Task<bool> Handle(
        UpdateCandidaturaCommand command,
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

        if (candidatura.Stato != command.Stato)
        {
            db.EventiCandidatura.Add(new EventoCandidatura
            {
                CandidaturaId = candidatura.Id,
                Data = timeProvider.GetLocalNow().DateTime,
                Tipo = TipoEventoCandidatura.CambioStato,
                Testo = $"{StatiCandidatura.Nome(candidatura.Stato)} → {StatiCandidatura.Nome(command.Stato)}"
            });
        }

        DatiCandidatura.Applica(command, candidatura);

        await db.SaveChangesAsync(ct);

        return true;
    }
}
