namespace LifeCore.Domain.Entities;

/// <summary>
/// Chilometraggio letto sul cruscotto in una data.
/// </summary>
public class LetturaKm
{
    public int Id { get; set; }

    public int VeicoloId { get; set; }

    public Veicolo? Veicolo { get; set; }

    public DateOnly Data { get; set; }

    public int Km { get; set; }
}
