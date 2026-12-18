namespace LifeCore.Domain.Entities;

/// <summary>
/// Un veicolo dell'utente, con i dati per calcolare le scadenze.
/// </summary>
public class Veicolo
{
    public int Id { get; set; }

    /// <summary>Nome con cui chiamarlo (es. "La Panda").</summary>
    public string Nome { get; set; } = string.Empty;

    public string? Marca { get; set; }

    public string? Modello { get; set; }

    public string? Targa { get; set; }

    public int? Anno { get; set; }

    public string? Alimentazione { get; set; }

    /// <summary>Serve per la prima revisione (4 anni dopo).</summary>
    public DateOnly? DataImmatricolazione { get; set; }

    /// <summary>Tagliando ogni N km (quello che arriva prima, con i mesi).</summary>
    public int? TagliandoOgniKm { get; set; } = 30_000;

    /// <summary>Tagliando ogni N mesi (quello che arriva prima, con i km).</summary>
    public int? TagliandoOgniMesi { get; set; } = 12;

    #region Carta di circolazione (tra parentesi il codice del campo)

    /// <summary>Numero di telaio, VIN (E).</summary>
    public string? Telaio { get; set; }

    /// <summary>Cilindrata in cm³ (P.1).</summary>
    public int? Cilindrata { get; set; }

    /// <summary>Potenza massima in kW (P.2).</summary>
    public int? PotenzaKw { get; set; }

    /// <summary>Posti a sedere, conducente compreso (S.1).</summary>
    public int? Posti { get; set; }

    /// <summary>Classe ambientale, es. "Euro 6D" (V.9).</summary>
    public string? ClasseAmbientale { get; set; }

    /// <summary>Misura degli pneumatici omologati, es. "175/65 R14 82T".</summary>
    public string? Pneumatici { get; set; }

    /// <summary>Colore (R).</summary>
    public string? Colore { get; set; }

    #endregion

    public string? Note { get; set; }

    /// <summary><see langword="false"/> per un'auto venduta: lo storico resta.</summary>
    public bool Attivo { get; set; } = true;
}
