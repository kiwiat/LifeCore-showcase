namespace LifeCore.Domain.Entities;

/// <summary>
/// Oggetto che deve stare nel veicolo (triangolo, kit di pronto soccorso...).
/// </summary>
public class OggettoABordo
{
    public int Id { get; set; }

    public int VeicoloId { get; set; }

    public Veicolo? Veicolo { get; set; }

    public string Nome { get; set; } = string.Empty;

    public bool Presente { get; set; } = true;

    /// <summary>Per gli oggetti che scadono (kit di pronto soccorso, estintore).</summary>
    public DateOnly? Scadenza { get; set; }

    public string? Note { get; set; }
}
