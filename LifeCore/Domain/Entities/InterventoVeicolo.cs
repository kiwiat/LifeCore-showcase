using LifeCore.Features.Auto.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Tagliando, revisione, assicurazione, bollo o altro intervento su un veicolo.
/// Il costo resta qui: nessun movimento viene creato in automatico.
/// </summary>
public class InterventoVeicolo
{
    public int Id { get; set; }

    public int VeicoloId { get; set; }

    public Veicolo? Veicolo { get; set; }

    public TipoIntervento Tipo { get; set; }

    public DateOnly Data { get; set; }

    /// <summary>Km al momento dell'intervento (servono per il prossimo tagliando).</summary>
    public int? Km { get; set; }

    /// <summary>Officina, centro revisioni, compagnia assicurativa...</summary>
    public string? Luogo { get; set; }

    public decimal? Costo { get; set; }

    public string? Descrizione { get; set; }

    /// <summary>Per la revisione: superata, da ripetere...</summary>
    public string? Esito { get; set; }

    /// <summary>
    /// Fino a quando vale (assicurazione, bollo) o prossima scadenza indicata a mano.
    /// Se manca, per revisione e tagliando viene calcolata.
    /// </summary>
    public DateOnly? ValidoFino { get; set; }

    public string? Note { get; set; }
}
