using LifeCore.Features.Movimenti.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Scadenza di una ricorrenza non automatica, in attesa che l'utente
/// la confermi (diventando un <see cref="Movimento"/>) o la salti.
/// </summary>
public class MovimentoDaConfermare
{
    public int Id { get; set; }

    public int RicorrenzaId { get; set; }

    public Ricorrenza? Ricorrenza { get; set; }

    /// <summary>
    /// Numero dell'occorrenza della ricorrenza (1 = prima scadenza).
    /// </summary>
    public int Occorrenza { get; set; }

    public DateOnly Data { get; set; }

    public TipoMovimento Tipo { get; set; }

    /// <summary>
    /// Importo proposto, modificabile al momento della conferma.
    /// </summary>
    public decimal Importo { get; set; }

    public string Descrizione { get; set; } = string.Empty;

    public int CategoriaId { get; set; }

    public Categoria? Categoria { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Il movimento confermato avrà il round-up, calcolato sull'importo confermato.
    /// </summary>
    public bool ApplicaRoundUp { get; set; }

    public bool ApplicaSaveback { get; set; }

    public int ContoId { get; set; } = Conto.IdPrincipale;

    public int? ContoDestinazioneId { get; set; }
}
