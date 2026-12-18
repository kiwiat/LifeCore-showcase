namespace LifeCore.Features.Auto.Enums;

/// <summary>
/// Tipo di intervento registrato su un veicolo.
/// Tagliando, revisione, assicurazione e bollo hanno una scadenza calcolata.
/// </summary>
public enum TipoIntervento
{
    Tagliando = 1,
    Revisione = 2,
    Assicurazione = 3,
    Bollo = 4,
    Gomme = 5,
    Riparazione = 6,
    Altro = 7
}

/// <summary>
/// Esito di una voce in un giro di controllo.
/// </summary>
public enum EsitoControllo
{
    Ok = 1,
    DaTenereDOcchio = 2,
    DaSistemare = 3
}

/// <summary>
/// Stato di una scadenza.
/// </summary>
public enum StatoScadenza
{
    /// <summary>Mancano i dati per calcolarla (es. mai registrata).</summary>
    Sconosciuta = 0,
    Ok = 1,
    /// <summary>Entro 30 giorni o 1.000 km.</summary>
    InArrivo = 2,
    Scaduta = 3
}
