using System.Globalization;
using System.Net;
using System.Text;
using LifeCore.Features.Statistiche.Queries;

namespace LifeCore.Features.Statistiche.Services;

/// <summary>
/// Disegna il quadro delle spese come immagine SVG autonoma: il browser la converte in PNG da scaricare.
/// </summary>
public static class GraficoSpese
{
    /// <summary>
    /// Mesi mostrati al massimo: con più barre le etichette non si leggono.
    /// </summary>
    public const int MesiMostrati = 12;

    private const int Larghezza = 1200;
    private const int Margine = 60;
    private const int AltezzaRiga = 44;
    private const int AltezzaBarre = 220;

    private const string Testo = "#212529";
    private const string Tenue = "#6c757d";
    private const string Rosso = "#dc3545";
    private const string Blu = "#0d6efd";

    private static readonly CultureInfo Italiano = new("it-IT");

    /// <summary>
    /// Crea l'immagine: totali in alto, poi uscite per categoria e per mese.
    /// </summary>
    public static string Svg(QuadroSpeseDto quadro)
    {
        if (quadro.Dal is not { } dal)
            throw new ArgumentException("Non ci sono uscite da disegnare.", nameof(quadro));

        var inizioMesi = 250 + quadro.Categorie.Count * AltezzaRiga + 50;
        var altezza = inizioMesi + AltezzaBarre + 130;

        StringBuilder svg = new();
        svg.Append(Inv($"""<svg xmlns="http://www.w3.org/2000/svg" width="{Larghezza}" height="{altezza}" viewBox="0 0 {Larghezza} {altezza}" font-family="system-ui, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif">"""));
        svg.Append(Inv($"""<rect width="{Larghezza}" height="{altezza}" fill="#ffffff"/>"""));

        var giorni = quadro.Al.DayNumber - dal.DayNumber + 1;

        Scrivi(svg, Margine, 70, 34, Testo, "Quadro delle spese", grassetto: true);
        Scrivi(svg, Margine, 102, 18, Tenue, $"Dal {dal:dd/MM/yyyy} al {quadro.Al:dd/MM/yyyy} · {quadro.Numero} uscite registrate");
        Scrivi(svg, Larghezza - Margine, 70, 34, Rosso, Euro(quadro.Totale), "end", grassetto: true);
        Scrivi(svg, Larghezza - Margine, 102, 18, Tenue, $"in media {Euro(quadro.Totale / giorni)} al giorno", "end");

        Categorie(svg, quadro);
        Mesi(svg, quadro, inizioMesi);

        return svg.Append("</svg>").ToString();
    }

    private static void Categorie(StringBuilder svg, QuadroSpeseDto quadro)
    {
        const int inizioBarra = 270;
        const int larghezzaMassima = 640;

        Scrivi(svg, Margine, 175, 22, Testo, "Per categoria", grassetto: true);

        var massimo = quadro.Categorie.Max(c => c.Totale);
        var y = 205;

        foreach (var c in quadro.Categorie)
        {
            var larghezza = (double)(c.Totale / massimo) * larghezzaMassima;

            Scrivi(svg, inizioBarra - 16, y + 20, 17, Testo, c.Nome, "end");
            svg.Append(Inv($"""<rect x="{inizioBarra}" y="{y}" width="{larghezza:0.#}" height="28" rx="4" fill="{Rosso}"/>"""));
            Scrivi(svg, inizioBarra + larghezza + 12, y + 20, 17, Testo,
                $"{Euro(c.Totale)} · {(c.Totale / quadro.Totale * 100).ToString("0.#", Italiano)}%");

            y += AltezzaRiga;
        }
    }

    private static void Mesi(StringBuilder svg, QuadroSpeseDto quadro, int inizio)
    {
        var mesi = quadro.Mesi.TakeLast(MesiMostrati).ToList();
        var titolo = quadro.Mesi.Count > MesiMostrati ? $"Per mese (ultimi {MesiMostrati})" : "Per mese";

        Scrivi(svg, Margine, inizio, 22, Testo, titolo, grassetto: true);

        var massimo = Math.Max(mesi.Max(m => m.Totale), 0.01m);
        var passo = (Larghezza - 2.0 * Margine) / mesi.Count;
        var larghezza = Math.Min(passo * 0.6, 120);
        var terra = inizio + 50 + AltezzaBarre;

        for (var i = 0; i < mesi.Count; i++)
        {
            var centro = Margine + passo * (i + 0.5);
            var altezza = (double)(mesi[i].Totale / massimo) * AltezzaBarre;
            var etichetta = new DateOnly(mesi[i].Anno, mesi[i].Mese, 1).ToString("MMM yy", Italiano);

            svg.Append(Inv($"""<rect x="{centro - larghezza / 2:0.#}" y="{terra - altezza:0.#}" width="{larghezza:0.#}" height="{altezza:0.#}" rx="4" fill="{Blu}"/>"""));
            Scrivi(svg, centro, terra - altezza - 10, 16, Testo, mesi[i].Totale.ToString("N0", Italiano) + " €", "middle");
            Scrivi(svg, centro, terra + 26, 16, Tenue, etichetta, "middle");
        }

        svg.Append(Inv($"""<line x1="{Margine}" y1="{terra}" x2="{Larghezza - Margine}" y2="{terra}" stroke="#ced4da"/>"""));
        Scrivi(svg, Margine, terra + 58, 14, Tenue, "Il primo e l'ultimo mese possono essere incompleti. Trasferimenti al deposito e round-up esclusi.");
    }

    private static void Scrivi(
        StringBuilder svg, double x, double y, int dimensione, string colore, string testo,
        string ancora = "start", bool grassetto = false) =>
        svg.Append(Inv($"""<text x="{x:0.#}" y="{y:0.#}" font-size="{dimensione}" font-weight="{(grassetto ? 600 : 400)}" fill="{colore}" text-anchor="{ancora}">{WebUtility.HtmlEncode(testo)}</text>"""));

    // Nell'SVG i decimali vogliono il punto, qualunque sia la lingua del server.
    private static string Inv(FormattableString testo) => FormattableString.Invariant(testo);

    private static string Euro(decimal importo) => importo.ToString("N2", Italiano) + " €";
}
