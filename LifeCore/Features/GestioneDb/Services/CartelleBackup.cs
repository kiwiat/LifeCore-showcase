using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Un file di backup, locale (.bak) o nel cloud (.bak.enc), con il suo manifest se c'è.
/// </summary>
public record FileBackup(string Nome, string Percorso, DateTimeOffset Data, long Dimensione, ManifestBackup? Manifest);

/// <summary>
/// Trova le cartelle dei backup (locale e cloud) e i file che contengono.
/// </summary>
public class CartelleBackup(IOptionsMonitor<OpzioniBackup> opzioni, IHostEnvironment ambiente)
{
    public const string NomeCartellaCloud = "LifeCoreBackup";

    /// <summary>
    /// Nome stabile di questo computer, come lo scrivono anche gli script nei manifest
    /// (vedi nome_computer in scripts/_common.sh).
    /// </summary>
    /// <remarks>
    /// Su macOS il nome di rete (Environment.MachineName) lo assegna il router e può cambiare:
    /// si usa quello impostato in Impostazioni di Sistema (scutil --get LocalHostName).
    /// </remarks>
    public static string Computer => NomeComputer.Value;

    private static readonly Lazy<string> NomeComputer = new(() =>
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            try
            {
                using var scutil = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("scutil", "--get LocalHostName")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });

                var nome = scutil?.StandardOutput.ReadToEnd().Trim();
                scutil?.WaitForExit();

                if (!string.IsNullOrEmpty(nome))
                    return nome;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // scutil non disponibile: si usa il nome di rete.
            }
        }

        return Environment.MachineName.Split('.')[0];
    });

    public static string Sistema =>
        RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macOS"
        : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "Linux"
        : "Windows";

    public OpzioniBackup Opzioni => opzioni.CurrentValue;

    public string CartellaLocale =>
        Opzioni.CartellaLocale
        ?? Path.GetFullPath(Path.Join(ambiente.ContentRootPath, "..", "DBBackup"));

    /// <summary>
    /// File che la sincronizzazione con rclone (Linux) aggiorna nella cartella cloud dopo ogni passaggio riuscito.
    /// Google Drive per desktop non lo crea: sul Mac non c'è.
    /// </summary>
    public const string NomeFileSincronizzazione = ".sincronizzazione-rclone";

    /// <summary>
    /// Cartella cloud, o <see langword="null"/> se Google Drive non c'è.
    /// Cercata a ogni chiamata: Drive può essere installato ad app avviata.
    /// </summary>
    public string? CartellaCloud =>
        !string.IsNullOrWhiteSpace(Opzioni.CartellaCloud)
            ? Opzioni.CartellaCloud
            : CartellaCloudPredefinita(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>
    /// Cartella cloud nella home dell'utente (vedi cloud_dir in scripts/_common.sh):
    /// <list type="bullet">
    /// <item>macOS: LifeCoreBackup in Google Drive per desktop ("Il mio Drive" o "My Drive");</item>
    /// <item>Linux: ~/GoogleDrive/LifeCoreBackup, la copia locale sincronizzata con rclone.</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// La cartella di rclone deve già esistere (la crea la prima sincronizzazione):
    /// così l'app non scrive mai in una cartella che nessuno porta su Drive.
    /// </remarks>
    public static string? CartellaCloudPredefinita(string home)
    {
        var cloudStorage = Path.Join(home, "Library", "CloudStorage");

        if (Directory.Exists(cloudStorage))
        {
            var drive = Directory.GetDirectories(cloudStorage, "GoogleDrive-*")
                .SelectMany(account => new[] { "Il mio Drive", "My Drive" }.Select(d => Path.Join(account, d)))
                .FirstOrDefault(Directory.Exists);

            if (drive is not null)
                return Path.Join(drive, NomeCartellaCloud);
        }

        var rclone = Path.Join(home, "GoogleDrive", NomeCartellaCloud);

        return Directory.Exists(rclone) ? rclone : null;
    }

    /// <summary>
    /// Ultima sincronizzazione riuscita con rclone; <see langword="null"/> con Google Drive per desktop.
    /// </summary>
    public DateTimeOffset? UltimaSincronizzazioneCloud =>
        CartellaCloud is { } cloud && File.Exists(Path.Join(cloud, NomeFileSincronizzazione))
            ? new DateTimeOffset(File.GetLastWriteTime(Path.Join(cloud, NomeFileSincronizzazione)))
            : null;

    public bool PasswordConfigurata => !string.IsNullOrEmpty(Opzioni.Password);

    /// <summary>
    /// Backup in una cartella, dal più recente. Ignora le copie di sicurezza di ripristini e migrations.
    /// </summary>
    /// <summary>
    /// Copia di sicurezza fatta prima di un ripristino (_pre-restore) o delle migrations (_pre-migrations):
    /// non è un backup da elencare, confrontare o ruotare.
    /// </summary>
    public static bool CopiaDiSicurezza(string nome) => nome.Contains("_pre-", StringComparison.Ordinal);

    public async Task<List<FileBackup>> ElencaAsync(string? cartella, string estensione, CancellationToken ct)
    {
        if (cartella is null || !Directory.Exists(cartella))
            return [];

        var risultato = new List<FileBackup>();

        foreach (var percorso in Directory.GetFiles(cartella, "LifeCoreDb_*" + estensione))
        {
            var nome = Path.GetFileName(percorso);

            if (CopiaDiSicurezza(nome))
                continue;

            var manifest = await ManifestBackup.LeggiAsync(Path.Join(cartella, ManifestBackup.NomePer(nome)), ct);
            var info = new FileInfo(percorso);

            risultato.Add(new FileBackup(nome, percorso, manifest?.Creato ?? DataDalNome(nome) ?? info.LastWriteTime, info.Length, manifest));
        }

        return risultato.OrderByDescending(f => f.Data).ToList();
    }

    /// <summary>
    /// Nome di un nuovo backup, come in scripts/db-backup.sh: LifeCoreDb_2026-10-25_1549_pc-mac.bak.
    /// </summary>
    /// <remarks>
    /// Il computer nel nome evita che due computer, con un backup nello stesso minuto,
    /// scrivano lo stesso file nella cartella cloud condivisa (resterebbe solo uno dei due).
    /// Nel nome restano solo lettere, cifre e trattini; il nome vero è nel manifest.
    /// </remarks>
    public static string NomeBackup(string database, DateTimeOffset data, string computer) =>
        $"{database}_{data:yyyy-MM-dd_HHmm}_{Regex.Replace(computer, "[^A-Za-z0-9-]", "-")}.bak";

    /// <summary>
    /// Data dal nome (LifeCoreDb_2026-10-22_1739.bak, o con il computer dopo l'ora), per i backup senza manifest.
    /// </summary>
    private static DateTimeOffset? DataDalNome(string nome)
    {
        var parti = nome.Split('_', '.');

        return parti.Length >= 3 &&
               DateTime.TryParseExact($"{parti[1]}_{parti[2]}", "yyyy-MM-dd_HHmm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var data)
            ? new DateTimeOffset(data)
            : null;
    }

    public Task<UltimoAllineamento?> LeggiAllineamentoAsync(CancellationToken ct) =>
        LeggiJsonAsync<UltimoAllineamento>(Path.Join(CartellaLocale, UltimoAllineamento.NomeFile), ct);

    public Task SalvaAllineamentoAsync(UltimoAllineamento allineamento, CancellationToken ct) =>
        File.WriteAllTextAsync(
            Path.Join(CartellaLocale, UltimoAllineamento.NomeFile),
            ManifestBackup.Serializza(allineamento),
            ct);

    private static async Task<T?> LeggiJsonAsync<T>(string percorso, CancellationToken ct) where T : class
    {
        if (!File.Exists(percorso))
            return null;

        try
        {
            return ManifestBackup.Deserializza<T>(await File.ReadAllTextAsync(percorso, ct));
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
