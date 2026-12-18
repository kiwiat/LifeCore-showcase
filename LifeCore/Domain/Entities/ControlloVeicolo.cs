using LifeCore.Features.Auto.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Voce della checklist dei controlli di un veicolo (es. "Pressione pneumatici").
/// </summary>
public class VoceControllo
{
    public int Id { get; set; }

    public int VeicoloId { get; set; }

    public Veicolo? Veicolo { get; set; }

    public string Nome { get; set; } = string.Empty;

    public int Ordine { get; set; }
}

/// <summary>
/// Un giro di controllo: in una data, l'esito di alcune voci della checklist.
/// </summary>
public class ControlloVeicolo
{
    public int Id { get; set; }

    public int VeicoloId { get; set; }

    public Veicolo? Veicolo { get; set; }

    public DateOnly Data { get; set; }

    public int? Km { get; set; }

    public string? Note { get; set; }

    public List<EsitoVoceControllo> Esiti { get; set; } = [];
}

/// <summary>
/// Esito di una voce in un giro di controllo.
/// </summary>
public class EsitoVoceControllo
{
    public int Id { get; set; }

    public int ControlloId { get; set; }

    public int VoceId { get; set; }

    public VoceControllo? Voce { get; set; }

    public EsitoControllo Esito { get; set; }

    public string? Nota { get; set; }
}
