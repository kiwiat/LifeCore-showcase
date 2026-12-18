namespace LifeCore.Features.FattureLuce.Enums;

/// <summary>
/// Identifica il campo utilizzato per ordinare le fatture.
/// </summary>
public enum OrdinaFatturePer
{
    /// <summary>
    /// Ordina per data di emissione.
    /// </summary>
    DataEmissione,

    /// <summary>
    /// Ordina per data di scadenza.
    /// </summary>
    DataScadenza,

    /// <summary>
    /// Ordina per importo.
    /// </summary>
    Importo,

    /// <summary>
    /// Ordina per mese di riferimento.
    /// </summary>
    MeseRiferimento
}