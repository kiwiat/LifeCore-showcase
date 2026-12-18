namespace LifeCore.Features.Movimenti.Enums;

/// <summary>
/// Che tipo di denaro contiene un conto.
/// </summary>
public enum TipoConto
{
    /// <summary>Soldi disponibili: stipendio e spese passano da qui.</summary>
    Liquidita = 1,

    /// <summary>
    /// Deposito di investimento (ETF): conta il capitale versato,
    /// non il valore di mercato, che oscilla e resta nell'app della banca.
    /// </summary>
    Investimento = 2
}
