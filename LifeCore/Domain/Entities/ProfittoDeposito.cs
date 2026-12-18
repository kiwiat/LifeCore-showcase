namespace LifeCore.Domain.Entities;

/// <summary>
/// Profitto (o perdita) di un deposito di investimento, letto nell'app della banca e inserito a mano.
/// Ogni aggiornamento è una riga nuova: vale l'ultimo, gli altri sono lo storico.
/// </summary>
/// <remarks>
/// È solo informativo: non sposta soldi e non cambia il versato, ma entra nel valore
/// del deposito (versato + profitto) e quindi nel patrimonio.
/// </remarks>
public class ProfittoDeposito
{
    public int Id { get; set; }

    public int ContoId { get; set; } = Conto.IdDeposito;

    public Conto? Conto { get; set; }

    /// <summary>
    /// Giorno in cui il profitto è stato letto.
    /// </summary>
    public DateOnly Data { get; set; }

    /// <summary>
    /// Guadagno (positivo) o perdita (negativa) rispetto al versato.
    /// </summary>
    public decimal Profitto { get; set; }
}
