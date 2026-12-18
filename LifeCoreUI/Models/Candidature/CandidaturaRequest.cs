using LifeCore.Domain.Entities;
using LifeCore.Features.Candidature.Queries;

namespace LifeCoreUI.Models.Candidature;

/// <summary>
/// Dati del modulo di una candidatura, usati sia per crearla sia per modificarla
/// (vedi CreateCandidaturaCommand e UpdateCandidaturaCommand nell'API).
/// </summary>
public class CandidaturaRequest
{
    public int Id { get; set; }

    public DateOnly DataCandidatura { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string Azienda { get; set; } = string.Empty;

    public string Ruolo { get; set; } = string.Empty;

    public string Portale { get; set; } = string.Empty;

    public TipoRapporto? Tipo { get; set; }

    public string? ClienteFinale { get; set; }

    public string? Agenzia { get; set; }

    public string? Referente { get; set; }

    public StatoCandidatura Stato { get; set; } = StatoCandidatura.Inviata;

    public string? Sede { get; set; }

    public ModalitaLavoro? Modalita { get; set; }

    public int? DistanzaKm { get; set; }

    public decimal? RalAnnuncioMin { get; set; }

    public decimal? RalAnnuncioMax { get; set; }

    public decimal? RalIndicata { get; set; }

    public decimal? RalProposta { get; set; }

    public string? Condizioni { get; set; }

    public int? Priorita { get; set; }

    public bool DaAvvisare { get; set; }

    public string? LinkOfferta { get; set; }

    public string? TestoAnnuncio { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Modulo già compilato con una candidatura esistente.
    /// </summary>
    public static CandidaturaRequest Da(CandidaturaDto c, string? testoAnnuncio) => new()
    {
        Id = c.Id,
        DataCandidatura = c.DataCandidatura,
        Azienda = c.Azienda,
        Ruolo = c.Ruolo,
        Portale = c.Portale,
        Tipo = c.Tipo,
        ClienteFinale = c.ClienteFinale,
        Agenzia = c.Agenzia,
        Referente = c.Referente,
        Stato = c.Stato,
        Sede = c.Sede,
        Modalita = c.Modalita,
        DistanzaKm = c.DistanzaKm,
        RalAnnuncioMin = c.RalAnnuncioMin,
        RalAnnuncioMax = c.RalAnnuncioMax,
        RalIndicata = c.RalIndicata,
        RalProposta = c.RalProposta,
        Condizioni = c.Condizioni,
        Priorita = c.Priorita,
        DaAvvisare = c.DaAvvisare,
        LinkOfferta = c.LinkOfferta,
        TestoAnnuncio = testoAnnuncio,
        Note = c.Note
    };

    /// <summary>
    /// Copia, per modificare il modulo senza toccare i dati di partenza.
    /// </summary>
    public CandidaturaRequest Copia() => (CandidaturaRequest)MemberwiseClone();
}
