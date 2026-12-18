using LifeCore.Features.Movimenti.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Entrata o uscita di denaro sul conto.
/// L'importo è sempre positivo: il segno dipende dal <see cref="Tipo"/>.
/// </summary>
public class Movimento
{
    public int Id { get; set; }

    public TipoMovimento Tipo { get; set; }

    public DateOnly Data { get; set; }

    public decimal Importo { get; set; }

    public string Descrizione { get; set; } = string.Empty;

    public int CategoriaId { get; set; }

    public Categoria? Categoria { get; set; }

    /// <summary>
    /// Conto del movimento; per un trasferimento è il conto da cui escono i soldi.
    /// </summary>
    public int ContoId { get; set; } = Conto.IdPrincipale;

    public Conto? Conto { get; set; }

    /// <summary>
    /// Solo per i trasferimenti: conto in cui entrano i soldi.
    /// </summary>
    public int? ContoDestinazioneId { get; set; }

    public Conto? ContoDestinazione { get; set; }

    public string? Note { get; set; }

    public OrigineMovimento Origine { get; set; } = OrigineMovimento.Manuale;

    /// <summary>
    /// Pagamento con round-up (solo per le uscite).
    /// </summary>
    public bool ApplicaRoundUp { get; set; }

    /// <summary>
    /// Importo arrotondato e investito dalla banca; esce dal conto ma non è una spesa.
    /// Calcolato da <see cref="Features.Movimenti.RoundUp"/> quando il movimento viene salvato.
    /// </summary>
    public decimal RoundUp { get; set; }

    /// <summary>
    /// Pagamento con saveback (solo per le uscite).
    /// </summary>
    public bool ApplicaSaveback { get; set; }

    /// <summary>
    /// Importo versato dalla banca nel deposito ETF (1% del pagamento): non esce dal conto.
    /// Calcolato da <see cref="Features.Movimenti.Saveback"/> quando il movimento viene salvato.
    /// </summary>
    public decimal Saveback { get; set; }

    /// <summary>
    /// Imposta round-up e saveback con i relativi importi: valgono solo per le uscite
    /// (pagamenti con carta), per entrate e trasferimenti non si applicano mai.
    /// </summary>
    public void ImpostaPagamentoCarta(bool roundUp, bool saveback)
    {
        var uscita = Tipo == TipoMovimento.Uscita;

        ApplicaRoundUp = roundUp && uscita;
        RoundUp = ApplicaRoundUp ? Features.Movimenti.RoundUp.Calcola(Importo) : 0;

        ApplicaSaveback = saveback && uscita;
        Saveback = ApplicaSaveback ? Features.Movimenti.Saveback.Calcola(Importo) : 0;
    }

    /// <summary>
    /// Fattura che ha generato il movimento, se l'origine è <see cref="OrigineMovimento.Fattura"/>.
    /// </summary>
    public int? FatturaId { get; set; }

    public Fattura? Fattura { get; set; }

    /// <summary>
    /// Ricorrenza che ha generato il movimento, se l'origine è <see cref="OrigineMovimento.Ricorrenza"/>.
    /// </summary>
    public int? RicorrenzaId { get; set; }

    public Ricorrenza? Ricorrenza { get; set; }

    /// <summary>
    /// Numero dell'occorrenza della ricorrenza (1 = prima scadenza).
    /// </summary>
    public int? Occorrenza { get; set; }
}
