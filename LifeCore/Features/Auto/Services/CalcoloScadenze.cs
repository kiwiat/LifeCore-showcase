using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Enums;

namespace LifeCore.Features.Auto.Services;

/// <summary>
/// Una scadenza del veicolo: per data, per km o entrambe (il tagliando, "quello che arriva prima").
/// </summary>
public record ScadenzaDto(
    TipoIntervento Tipo,
    DateOnly? Data,
    int? Km,
    int? GiorniMancanti,
    int? KmMancanti,
    StatoScadenza Stato,
    string Spiegazione);

/// <summary>
/// Calcola le scadenze di revisione, tagliando, assicurazione e bollo dagli interventi registrati.
/// </summary>
public static class CalcoloScadenze
{
    public const int GiorniPreavviso = 30;
    public const int KmPreavviso = 1_000;

    public static List<ScadenzaDto> Calcola(
        Veicolo veicolo,
        IReadOnlyCollection<InterventoVeicolo> interventi,
        int? kmAttuali,
        DateOnly oggi)
    {
        InterventoVeicolo? Ultimo(TipoIntervento tipo) => interventi
            .Where(i => i.Tipo == tipo)
            .OrderByDescending(i => i.Data)
            .ThenByDescending(i => i.Id)
            .FirstOrDefault();

        return
        [
            Revisione(veicolo, Ultimo(TipoIntervento.Revisione), oggi),
            Tagliando(veicolo, Ultimo(TipoIntervento.Tagliando), kmAttuali, oggi),
            PerValidita(TipoIntervento.Assicurazione, Ultimo(TipoIntervento.Assicurazione), oggi),
            PerValidita(TipoIntervento.Bollo, Ultimo(TipoIntervento.Bollo), oggi)
        ];
    }

    /// <summary>
    /// Ogni 2 anni dall'ultima revisione; la prima 4 anni dopo l'immatricolazione.
    /// </summary>
    private static ScadenzaDto Revisione(Veicolo veicolo, InterventoVeicolo? ultima, DateOnly oggi)
    {
        if (ultima is not null)
        {
            var data = ultima.ValidoFino ?? ultima.Data.AddYears(2);
            return Crea(TipoIntervento.Revisione, data, null, null, oggi,
                ultima.ValidoFino is null ? "2 anni dopo l'ultima revisione" : "data indicata all'ultima revisione");
        }

        return veicolo.DataImmatricolazione is { } immatricolazione
            ? Crea(TipoIntervento.Revisione, immatricolazione.AddYears(4), null, null, oggi, "prima revisione: 4 anni dopo l'immatricolazione")
            : Sconosciuta(TipoIntervento.Revisione, "registra l'ultima revisione o la data di immatricolazione");
    }

    /// <summary>
    /// Ogni N km o N mesi dall'ultimo tagliando, quello che arriva prima.
    /// </summary>
    private static ScadenzaDto Tagliando(Veicolo veicolo, InterventoVeicolo? ultimo, int? kmAttuali, DateOnly oggi)
    {
        if (ultimo is null)
            return Sconosciuta(TipoIntervento.Tagliando, "registra l'ultimo tagliando");

        var data = ultimo.ValidoFino
                   ?? (veicolo.TagliandoOgniMesi is { } mesi ? ultimo.Data.AddMonths(mesi) : null);

        var km = ultimo.Km is { } kmTagliando && veicolo.TagliandoOgniKm is { } ogniKm
            ? kmTagliando + ogniKm
            : (int?)null;

        if (data is null && km is null)
            return Sconosciuta(TipoIntervento.Tagliando, "indica ogni quanti km o mesi va fatto");

        return Crea(TipoIntervento.Tagliando, data, km, kmAttuali, oggi, $"{Regola(veicolo)} dall'ultimo tagliando");
    }

    /// <summary>
    /// Assicurazione e bollo: valgono fino alla data indicata nell'ultimo pagamento.
    /// </summary>
    private static ScadenzaDto PerValidita(TipoIntervento tipo, InterventoVeicolo? ultimo, DateOnly oggi) =>
        ultimo?.ValidoFino is { } data
            ? Crea(tipo, data, null, null, oggi, "fino alla data indicata nell'ultimo pagamento")
            : Sconosciuta(tipo, "registra l'ultimo pagamento con la data di scadenza");

    private static string Regola(Veicolo veicolo) => (veicolo.TagliandoOgniKm, veicolo.TagliandoOgniMesi) switch
    {
        ({ } km, { } mesi) => $"{km:N0} km o {mesi} mesi",
        ({ } km, null) => $"{km:N0} km",
        (null, { } mesi) => $"{mesi} mesi",
        _ => "—"
    };

    private static ScadenzaDto Crea(
        TipoIntervento tipo,
        DateOnly? data,
        int? km,
        int? kmAttuali,
        DateOnly oggi,
        string spiegazione)
    {
        int? giorni = data is { } d ? d.DayNumber - oggi.DayNumber : null;
        int? kmMancanti = km is { } k && kmAttuali is { } attuali ? k - attuali : null;

        var stato = giorni < 0 || kmMancanti <= 0 ? StatoScadenza.Scaduta
            : giorni <= GiorniPreavviso || kmMancanti <= KmPreavviso ? StatoScadenza.InArrivo
            : StatoScadenza.Ok;

        return new ScadenzaDto(tipo, data, km, giorni, kmMancanti, stato, spiegazione);
    }

    private static ScadenzaDto Sconosciuta(TipoIntervento tipo, string spiegazione) =>
        new(tipo, null, null, null, null, StatoScadenza.Sconosciuta, spiegazione);
}
