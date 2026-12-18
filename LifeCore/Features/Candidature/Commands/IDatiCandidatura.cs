using LifeCore.Domain.Entities;

namespace LifeCore.Features.Candidature.Commands;

/// <summary>
/// Dati di una candidatura comuni a creazione e modifica.
/// </summary>
public interface IDatiCandidatura
{
    DateOnly DataCandidatura { get; }
    string Azienda { get; }
    string Ruolo { get; }
    string Portale { get; }
    StatoCandidatura Stato { get; }
    string? LinkOfferta { get; }
    string? Note { get; }
    TipoRapporto? Tipo { get; }
    string? ClienteFinale { get; }
    string? Agenzia { get; }
    string? Referente { get; }
    string? Sede { get; }
    ModalitaLavoro? Modalita { get; }
    int? DistanzaKm { get; }
    decimal? RalAnnuncioMin { get; }
    decimal? RalAnnuncioMax { get; }
    decimal? RalIndicata { get; }
    decimal? RalProposta { get; }
    string? Condizioni { get; }
    int? Priorita { get; }
    bool DaAvvisare { get; }
    string? TestoAnnuncio { get; }
}

public static class DatiCandidatura
{
    /// <summary>
    /// Copia i dati del comando sulla candidatura; i testi vuoti diventano null.
    /// </summary>
    public static void Applica(IDatiCandidatura dati, Candidatura candidatura)
    {
        candidatura.DataCandidatura = dati.DataCandidatura;
        candidatura.Azienda = dati.Azienda.Trim();
        candidatura.Ruolo = dati.Ruolo.Trim();
        candidatura.Portale = dati.Portale.Trim();
        candidatura.Stato = dati.Stato;
        candidatura.LinkOfferta = Testo(dati.LinkOfferta);
        candidatura.Note = Testo(dati.Note);
        candidatura.Tipo = dati.Tipo;
        candidatura.ClienteFinale = Testo(dati.ClienteFinale);
        candidatura.Agenzia = Testo(dati.Agenzia);
        candidatura.Referente = Testo(dati.Referente);
        candidatura.Sede = Testo(dati.Sede);
        candidatura.Modalita = dati.Modalita;
        candidatura.DistanzaKm = dati.DistanzaKm;
        candidatura.RalAnnuncioMin = dati.RalAnnuncioMin;
        candidatura.RalAnnuncioMax = dati.RalAnnuncioMax;
        candidatura.RalIndicata = dati.RalIndicata;
        candidatura.RalProposta = dati.RalProposta;
        candidatura.Condizioni = Testo(dati.Condizioni);
        candidatura.Priorita = dati.Priorita;
        candidatura.DaAvvisare = dati.DaAvvisare;
        candidatura.TestoAnnuncio = Testo(dati.TestoAnnuncio);
    }

    private static string? Testo(string? valore) => string.IsNullOrWhiteSpace(valore) ? null : valore.Trim();
}
