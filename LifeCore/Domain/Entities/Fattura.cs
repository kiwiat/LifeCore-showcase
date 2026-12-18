using LifeCore.Features.FattureLuce.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Rappresenta una fattura relativa a un servizio.
/// </summary>
public class Fattura
{
    public int Id { get; set; }

    public TipoFattura Tipo { get; set; }

    public string MeseRiferimento { get; set; } = string.Empty;

    public decimal Importo { get; set; }

    public DateOnly DataEmissione { get; set; }

    public DateOnly DataScadenza { get; set; }

    public bool Pagata { get; set; }

    public string? Note { get; set; }
}