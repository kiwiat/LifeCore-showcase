using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Movimento che si ripete (rata, stipendio, affitto, abbonamento).
/// Il job delle ricorrenze genera un movimento, o una proposta da confermare,
/// per ogni scadenza arrivata.
/// </summary>
public class Ricorrenza
{
    public int Id { get; set; }

    public string Descrizione { get; set; } = string.Empty;

    public TipoMovimento Tipo { get; set; }

    public decimal Importo { get; set; }

    public int CategoriaId { get; set; }

    public Categoria? Categoria { get; set; }

    public string? Note { get; set; }

    public FrequenzaRicorrenza Frequenza { get; set; }

    /// <summary>
    /// Data della prima scadenza: da qui si ricavano giorno (e mese, se annuale)
    /// di tutte le successive.
    /// </summary>
    public DateOnly DataInizio { get; set; }

    /// <summary>
    /// Numero totale di scadenze (es. 10 rate); <see langword="null"/> se non finisce.
    /// </summary>
    public int? NumeroOccorrenze { get; set; }

    /// <summary>
    /// Ultima data utile; <see langword="null"/> se non finisce.
    /// </summary>
    public DateOnly? DataFine { get; set; }

    /// <summary>
    /// <see langword="true"/>: il movimento viene registrato da solo.
    /// <see langword="false"/>: viene proposto in "Da confermare".
    /// </summary>
    public bool Automatica { get; set; }

    /// <summary>
    /// I movimenti generati sono pagati con carta con round-up (solo per le uscite).
    /// </summary>
    public bool ApplicaRoundUp { get; set; }

    /// <summary>
    /// I movimenti generati hanno il saveback (solo per le uscite).
    /// </summary>
    public bool ApplicaSaveback { get; set; }

    /// <summary>
    /// Conto dei movimenti generati; per un trasferimento (es. PAC) è il conto di partenza.
    /// </summary>
    public int ContoId { get; set; } = Conto.IdPrincipale;

    public Conto? Conto { get; set; }

    /// <summary>
    /// Solo per i trasferimenti: conto di arrivo.
    /// </summary>
    public int? ContoDestinazioneId { get; set; }

    public Conto? ContoDestinazione { get; set; }

    /// <summary>
    /// Scadenze già elaborate (registrate o proposte).
    /// Non torna mai indietro: un movimento generato e poi eliminato non viene ricreato.
    /// </summary>
    public int OccorrenzeGenerate { get; set; }

    /// <summary>
    /// <see langword="false"/> quando tutte le scadenze sono state elaborate.
    /// </summary>
    public bool Attiva { get; set; } = true;

    /// <summary>
    /// Data della scadenza numero <paramref name="indice"/> (0 = prima).
    /// Viene calcolata sempre dalla data di inizio: una ricorrenza del 31
    /// cade il 28/29 a febbraio e torna al 31 a marzo.
    /// </summary>
    public DateOnly DataOccorrenza(int indice) =>
        Frequenza == FrequenzaRicorrenza.Annuale
            ? DataInizio.AddYears(indice)
            : DataInizio.AddMonths(indice);

    /// <summary>
    /// Data della prossima scadenza da elaborare, o <see langword="null"/> se è conclusa.
    /// </summary>
    public DateOnly? ProssimaData()
    {
        if (NumeroOccorrenze.HasValue && OccorrenzeGenerate >= NumeroOccorrenze.Value)
            return null;

        var data = DataOccorrenza(OccorrenzeGenerate);

        return DataFine.HasValue && data > DataFine.Value ? null : data;
    }
}
