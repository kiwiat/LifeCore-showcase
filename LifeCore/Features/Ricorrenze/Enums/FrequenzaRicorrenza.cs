namespace LifeCore.Features.Ricorrenze.Enums;

/// <summary>
/// Ogni quanto si ripete una ricorrenza.
/// </summary>
public enum FrequenzaRicorrenza
{
    /// <summary>Ogni mese, nello stesso giorno della prima scadenza.</summary>
    Mensile = 1,

    /// <summary>Ogni anno, nello stesso giorno e mese della prima scadenza.</summary>
    Annuale = 2
}
