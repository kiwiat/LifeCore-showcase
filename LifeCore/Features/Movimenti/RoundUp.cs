namespace LifeCore.Features.Movimenti;

/// <summary>
/// Round-up della banca: a ogni pagamento con carta la spesa viene arrotondata
/// e la differenza investita in automatico (ETF).
/// </summary>
/// <remarks>
/// Il round-up non è una spesa: riduce il saldo del conto ma conta come risparmio investito.
/// Se la banca usa una regola diversa (minimo, moltiplicatore, cifre tonde) si cambia solo <see cref="Calcola"/>.
/// </remarks>
public static class RoundUp
{
    /// <summary>
    /// Differenza fino all'euro successivo; sulle cifre tonde la banca mette da parte un euro intero:
    /// 14,20 → 0,80; 14,95 → 0,05; 15,00 → 1,00.
    /// </summary>
    public static decimal Calcola(decimal importo)
    {
        if (importo <= 0)
            return 0;

        var differenza = Math.Ceiling(importo) - importo;

        return differenza == 0 ? 1 : differenza;
    }
}
