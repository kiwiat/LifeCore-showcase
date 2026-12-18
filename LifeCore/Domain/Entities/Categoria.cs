using LifeCore.Features.Movimenti.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Categoria di un movimento (es. Bollette, Stipendio).
/// Ogni categoria vale solo per le entrate o solo per le uscite.
/// </summary>
public class Categoria
{
    /// <summary>
    /// Categoria usata per i movimenti generati dal pagamento delle fatture.
    /// </summary>
    public const int IdBollette = 2;

    /// <summary>
    /// Categoria dei trasferimenti verso il deposito ETF (PAC, versamenti).
    /// </summary>
    public const int IdInvestimento = 15;

    /// <summary>
    /// Uscite per l'auto (carburante, pedaggi, tagliandi...): le statistiche le sommano da qui.
    /// </summary>
    public const int IdAuto = 17;

    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public TipoMovimento Tipo { get; set; }
}
