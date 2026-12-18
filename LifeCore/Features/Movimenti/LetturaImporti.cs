using System.Globalization;

namespace LifeCore.Features.Movimenti;

/// <summary>
/// Legge un importo scritto a mano, con la virgola all'italiana o con il punto,
/// e lo riscrive per un campo da modificare (usata da InputImporto nella UI).
/// </summary>
/// <remarks>
/// I campi numerici del browser accettano solo il punto: con "721,57" il valore veniva scartato
/// senza avvisi e restava quello precedente.
/// </remarks>
public static class LetturaImporti
{
    private static readonly CultureInfo Italiano = CultureInfo.GetCultureInfo("it-IT");

    /// <summary>
    /// Legge "721,57", "721.57", "1.234,56", "1,234.56", "€ 12", "-3,5".
    /// Con entrambi i separatori, l'ultimo è quello dei decimali e gli altri sono migliaia;
    /// con più punti o più virgole dello stesso tipo, sono migliaia.
    /// </summary>
    public static bool TryLeggi(string? testo, out decimal importo)
    {
        importo = 0;

        if (string.IsNullOrWhiteSpace(testo))
            return false;

        var pulito = new string(testo.Where(c => !char.IsWhiteSpace(c) && c != '€' && c != '\'').ToArray());

        var virgola = pulito.LastIndexOf(',');
        var punto = pulito.LastIndexOf('.');

        if (virgola >= 0 && punto >= 0)
        {
            // L'ultimo separatore è quello dei decimali.
            var decimali = virgola > punto ? ',' : '.';
            var migliaia = decimali == ',' ? '.' : ',';
            pulito = pulito.Replace(migliaia.ToString(), "").Replace(decimali, '.');
        }
        else if (virgola >= 0)
        {
            pulito = pulito.Count(c => c == ',') == 1 ? pulito.Replace(',', '.') : pulito.Replace(",", "");
        }
        else if (punto >= 0 && pulito.Count(c => c == '.') > 1)
        {
            pulito = pulito.Replace(".", "");
        }

        return decimal.TryParse(
            pulito,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out importo);
    }

    /// <summary>
    /// Importo da mostrare in un campo da modificare: virgola, senza migliaia, decimali solo se servono ("721,57", "12,5", "30").
    /// </summary>
    public static string Formatta(decimal importo) => importo.ToString("0.##", Italiano);
}
