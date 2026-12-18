using LifeCore.Features.Movimenti.Enums;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Dati comuni ai comandi di creazione e modifica di un movimento,
/// validati da <see cref="Validators.DatiMovimentoValidator"/>.
/// </summary>
public interface IDatiMovimento : IDatiConti
{

    DateOnly Data { get; }

    decimal Importo { get; }

    string Descrizione { get; }

    int CategoriaId { get; }

    string? Note { get; }
}

/// <summary>
/// Tipo e conti di un movimento o di una ricorrenza.
/// </summary>
public interface IDatiConti
{
    TipoMovimento Tipo { get; }

    /// <summary>
    /// Conto del movimento; per un trasferimento, quello di partenza.
    /// </summary>
    int ContoId { get; }

    /// <summary>
    /// Solo per i trasferimenti: conto di arrivo.
    /// </summary>
    int? ContoDestinazioneId { get; }
}
