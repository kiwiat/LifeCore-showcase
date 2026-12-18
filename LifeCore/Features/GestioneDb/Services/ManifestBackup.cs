using System.Text.Json;
using System.Text.Json.Serialization;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Impronta di una tabella: righe e checksum del contenuto (vedi scripts/sql/impronta.sql).
/// </summary>
public record ImprontaTabella(string Tabella, long Righe, long Impronta);

/// <summary>
/// Descrizione di un backup, salvata accanto al file (<c>.manifest.json</c>), in chiaro:
/// contiene solo numeri e impronte, nessun dato personale.
/// Serve a capire da quale computer viene un backup e se contiene gli stessi dati del database attuale.
/// </summary>
/// <param name="Versione">Versione del formato.</param>
/// <param name="File">Nome del file di backup (.bak).</param>
/// <param name="Computer">Nome del computer che l'ha creato.</param>
/// <param name="Sistema">macOS, Linux o Windows.</param>
/// <param name="Origine">app, job o script.</param>
/// <param name="Creato">Data e ora del backup.</param>
/// <param name="Tabelle">Impronta del contenuto al momento del backup.</param>
public record ManifestBackup(
    int Versione,
    string File,
    string Computer,
    string Sistema,
    string Origine,
    DateTimeOffset Creato,
    List<ImprontaTabella> Tabelle)
{
    public const string Estensione = ".manifest.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Nome del manifest di un backup: LifeCoreDb_2026-10-22_1739.bak → LifeCoreDb_2026-10-22_1739.manifest.json.
    /// </summary>
    public static string NomePer(string fileBackup) =>
        fileBackup[..fileBackup.IndexOf(".bak", StringComparison.Ordinal)] + Estensione;

    public Task SalvaAsync(string percorso, CancellationToken ct) =>
        System.IO.File.WriteAllTextAsync(percorso, JsonSerializer.Serialize(this, Json), ct);

    /// <summary>
    /// Legge un manifest; <see langword="null"/> se manca o non è leggibile.
    /// </summary>
    public static async Task<ManifestBackup?> LeggiAsync(string percorso, CancellationToken ct)
    {
        if (!System.IO.File.Exists(percorso))
            return null;

        try
        {
            return JsonSerializer.Deserialize<ManifestBackup>(await System.IO.File.ReadAllTextAsync(percorso, ct), Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Serializza(object valore) => JsonSerializer.Serialize(valore, Json);

    public static T? Deserializza<T>(string json) => JsonSerializer.Deserialize<T>(json, Json);
}
