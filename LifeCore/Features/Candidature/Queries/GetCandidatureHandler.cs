using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Queries;

/// <summary>
/// Richiede il recupero delle candidature con eventuali filtri e ordinamento.
/// </summary>
/// <param name="Stato">Filtra le candidature per stato.</param>
/// <param name="Portale">Filtra le candidature per portale.</param>
/// <param name="Azienda">Filtra le candidature per azienda.</param>
/// <param name="Testo">
/// Cerca ovunque: azienda, ruolo, cliente, agenzia, referente, sede, condizioni, note, annuncio e diario.
/// </param>
/// <param name="OrdineDecrescente">
/// Se <see langword="true"/>, ordina dalla candidatura più recente.
/// </param>
public record GetCandidatureQuery(
    StatoCandidatura? Stato = null,
    string? Portale = null,
    string? Azienda = null,
    bool OrdineDecrescente = true,
    string? Testo = null)
    : IRequest<List<CandidaturaDto>>;

/// <summary>
/// Rappresenta i dati di una candidatura restituiti dall'API.
/// </summary>
/// <param name="Id">Identificativo della candidatura.</param>
/// <param name="DataCandidatura">Data di invio della candidatura.</param>
/// <param name="Azienda">Azienda alla quale è stata inviata la candidatura.</param>
/// <param name="Ruolo">Ruolo della posizione.</param>
/// <param name="Portale">Portale utilizzato per la candidatura.</param>
/// <param name="Stato">Stato corrente della candidatura.</param>
/// <param name="LinkOfferta">Link all'offerta di lavoro.</param>
/// <param name="Note">Eventuali note associate alla candidatura.</param>
/// <param name="UltimoEvento">Data dell'ultima voce del diario, per vedere da quanto è ferma.</param>
/// <param name="DomandeAperte">Cose ancora da chiarire.</param>
public record CandidaturaDto(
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
    DateTime? UltimoEvento = null,
    int DomandeAperte = 0);

/// <summary>
/// Gestisce il recupero delle candidature.
/// </summary>
public class GetCandidatureHandler(
    AppDbContext db)
    : IRequestHandler<GetCandidatureQuery, List<CandidaturaDto>>
{
    /// <summary>
    /// Recupera le candidature applicando i filtri e l'ordinamento richiesti.
    /// </summary>
    /// <param name="query">Filtri e ordinamento da applicare.</param>
    /// <param name="ct">Token per annullare l'operazione.</param>
    /// <returns>Elenco delle candidature filtrate e ordinate.</returns>
    public Task<List<CandidaturaDto>> Handle(
        GetCandidatureQuery query,
        CancellationToken ct)
    {
        IQueryable<Candidatura> candidature = db.Candidatura
            .AsNoTracking();

        if (query.Stato.HasValue)
        {
            candidature = candidature.Where(
                c => c.Stato == query.Stato.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Portale))
        {
            candidature = candidature.Where(
                c => c.Portale == query.Portale);
        }

        if (!string.IsNullOrWhiteSpace(query.Azienda))
        {
            candidature = candidature.Where(
                c => c.Azienda.Contains(query.Azienda));
        }

        if (!string.IsNullOrWhiteSpace(query.Testo))
        {
            var testo = query.Testo.Trim();

            candidature = candidature.Where(c =>
                c.Azienda.Contains(testo)
                || c.Ruolo.Contains(testo)
                || (c.Agenzia != null && c.Agenzia.Contains(testo))
                || (c.ClienteFinale != null && c.ClienteFinale.Contains(testo))
                || (c.Referente != null && c.Referente.Contains(testo))
                || (c.Condizioni != null && c.Condizioni.Contains(testo))
                || (c.Sede != null && c.Sede.Contains(testo))
                || (c.Note != null && c.Note.Contains(testo))
                || (c.TestoAnnuncio != null && c.TestoAnnuncio.Contains(testo))
                || c.Eventi.Any(e => e.Testo.Contains(testo) || (e.Persona != null && e.Persona.Contains(testo))));
        }

        candidature = query.OrdineDecrescente
            ? candidature.OrderByDescending(c => c.DataCandidatura)
            : candidature.OrderBy(c => c.DataCandidatura);

        return candidature
            .Select(c => new CandidaturaDto(
                c.Id,
                c.DataCandidatura,
                c.Azienda,
                c.Ruolo,
                c.Portale,
                c.Stato,
                c.LinkOfferta,
                c.Note,
                c.Tipo,
                c.ClienteFinale,
                c.Agenzia,
                c.Referente,
                c.Sede,
                c.Modalita,
                c.DistanzaKm,
                c.RalAnnuncioMin,
                c.RalAnnuncioMax,
                c.RalIndicata,
                c.RalProposta,
                c.Condizioni,
                c.Priorita,
                c.DaAvvisare,
                c.Eventi.Max(e => (DateTime?)e.Data),
                c.Domande.Count(d => !d.Chiarita)))
            .ToListAsync(ct);
    }
}