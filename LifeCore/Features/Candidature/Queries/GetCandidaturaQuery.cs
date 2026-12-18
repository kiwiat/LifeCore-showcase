using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Queries;

/// <summary>
/// Richiede la scheda di una candidatura, con annuncio, diario, domande e avvisi.
/// </summary>
public record GetCandidaturaQuery(int Id) : IRequest<CandidaturaDettaglioDto?>;

/// <summary>
/// Una voce del diario.
/// </summary>
public record EventoCandidaturaDto(
    int Id,
    DateTime Data,
    TipoEventoCandidatura Tipo,
    string? Persona,
    string Testo);

/// <summary>
/// Una cosa da chiarire.
/// </summary>
public record DomandaCandidaturaDto(int Id, string Testo, bool Chiarita, string? Risposta);

/// <summary>
/// Un'altra candidatura legata a questa (stesso cliente, stessa azienda o ancora in corso).
/// </summary>
public record CandidaturaCollegataDto(
    int Id,
    string Azienda,
    string Ruolo,
    StatoCandidatura Stato,
    string? Referente,
    bool DaAvvisare);

/// <summary>
/// Scheda di una candidatura.
/// </summary>
/// <param name="Eventi">Diario, dalla voce più recente.</param>
/// <param name="Domande">Cose da chiarire, prima quelle aperte.</param>
/// <param name="StessoCliente">Altre candidature in corso con lo stesso cliente finale: doppia candidatura.</param>
/// <param name="StessaAzienda">Altre candidature con la stessa azienda, anche concluse.</param>
/// <param name="AltreInCorso">Le altre candidature in corso: chi avvisare se si accetta questa.</param>
public record CandidaturaDettaglioDto(
    CandidaturaDto Candidatura,
    string? TestoAnnuncio,
    List<EventoCandidaturaDto> Eventi,
    List<DomandaCandidaturaDto>? Domande = null,
    List<CandidaturaCollegataDto>? StessoCliente = null,
    List<CandidaturaCollegataDto>? StessaAzienda = null,
    List<CandidaturaCollegataDto>? AltreInCorso = null);

/// <summary>
/// Restituisce la scheda, o <see langword="null"/> se la candidatura non esiste.
/// </summary>
public class GetCandidaturaHandler(AppDbContext db)
    : IRequestHandler<GetCandidaturaQuery, CandidaturaDettaglioDto?>
{
    public async Task<CandidaturaDettaglioDto?> Handle(GetCandidaturaQuery query, CancellationToken ct)
    {
        var c = await db.Candidatura
            .AsNoTracking()
            .Include(c => c.Eventi)
            .Include(c => c.Domande)
            .FirstOrDefaultAsync(c => c.Id == query.Id, ct);

        if (c is null)
            return null;

        var eventi = c.Eventi
            .OrderByDescending(e => e.Data)
            .ThenByDescending(e => e.Id)
            .Select(e => new EventoCandidaturaDto(e.Id, e.Data, e.Tipo, e.Persona, e.Testo))
            .ToList();

        var domande = c.Domande
            .OrderBy(d => d.Chiarita)
            .ThenBy(d => d.Id)
            .Select(d => new DomandaCandidaturaDto(d.Id, d.Testo, d.Chiarita, d.Risposta))
            .ToList();

        // Le altre candidature sono poche: si leggono tutte e si confrontano qui, senza distinguere maiuscole.
        var altre = await db.Candidatura
            .AsNoTracking()
            .Where(a => a.Id != c.Id)
            .Select(a => new { a.Id, a.Azienda, a.Ruolo, a.Stato, a.Referente, a.DaAvvisare, a.ClienteFinale })
            .ToListAsync(ct);

        static bool Uguali(string? a, string? b) =>
            a is not null && b is not null && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

        var stessoCliente = altre
            .Where(a => !StatiCandidatura.Conclusa(a.Stato) && Uguali(a.ClienteFinale, c.ClienteFinale))
            .Select(a => new CandidaturaCollegataDto(a.Id, a.Azienda, a.Ruolo, a.Stato, a.Referente, a.DaAvvisare))
            .ToList();

        var stessaAzienda = altre
            .Where(a => Uguali(a.Azienda, c.Azienda))
            .Select(a => new CandidaturaCollegataDto(a.Id, a.Azienda, a.Ruolo, a.Stato, a.Referente, a.DaAvvisare))
            .ToList();

        var altreInCorso = altre
            .Where(a => !StatiCandidatura.Conclusa(a.Stato) && a.Stato != StatoCandidatura.DaValutare)
            .OrderByDescending(a => a.DaAvvisare)
            .ThenBy(a => a.Azienda)
            .Select(a => new CandidaturaCollegataDto(a.Id, a.Azienda, a.Ruolo, a.Stato, a.Referente, a.DaAvvisare))
            .ToList();

        return new CandidaturaDettaglioDto(
            new CandidaturaDto(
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
                eventi.FirstOrDefault()?.Data,
                domande.Count(d => !d.Chiarita)),
            c.TestoAnnuncio,
            eventi,
            domande,
            stessoCliente,
            stessaAzienda,
            altreInCorso);
    }
}
