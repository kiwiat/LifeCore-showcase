namespace LifeCore.Features.Movimenti.Enums;

/// <summary>
/// Indica se un movimento aumenta o diminuisce il saldo del conto.
/// </summary>
public enum TipoMovimento
{
    /// <summary>Denaro in arrivo (stipendio, rimborsi...).</summary>
    Entrata = 1,

    /// <summary>Denaro in uscita (spese, fatture pagate...).</summary>
    Uscita = 2,

    /// <summary>
    /// Spostamento tra due conti propri (es. PAC dal conto al deposito ETF):
    /// non è né un'entrata né una spesa.
    /// </summary>
    Trasferimento = 3
}
