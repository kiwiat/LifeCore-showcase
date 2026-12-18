namespace LifeCore.Features.Movimenti;

/// <summary>
/// Saveback della banca: una percentuale fissa di ogni pagamento con carta
/// viene versata dalla banca nel deposito ETF.
/// </summary>
/// <remarks>
/// A differenza del round-up non esce dal conto: è denaro in più, che entra nel deposito.
/// </remarks>
public static class Saveback
{
    public const decimal Percentuale = 0.01m;

    /// <summary>
    /// 1% dell'importo, arrotondato al centesimo: 14,30 → 0,14; 49,90 → 0,50.
    /// </summary>
    public static decimal Calcola(decimal importo) =>
        importo <= 0 ? 0 : Math.Round(importo * Percentuale, 2, MidpointRounding.AwayFromZero);
}
