namespace LifeCore.Features.Movimenti.Enums;

/// <summary>
/// Indica come è stato creato un movimento.
/// </summary>
public enum OrigineMovimento
{
    /// <summary>Inserito a mano dall'utente.</summary>
    Manuale = 1,

    /// <summary>Creato automaticamente dal pagamento di una fattura.</summary>
    Fattura = 2,

    /// <summary>Generato da una ricorrenza (rata, stipendio, abbonamento...).</summary>
    Ricorrenza = 3
}
