namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Configurazione dei backup (sezione "Backup"). Nessun valore è obbligatorio:
/// la password va negli user-secrets (Backup:Password, vedi scripts/set-backup-password.sh).
/// </summary>
public class OpzioniBackup
{
    public const string Sezione = "Backup";

    /// <summary>
    /// Cartella dei backup sul computer; di default DBBackup/ nella root del repository.
    /// Deve essere la stessa montata nel container SQL Server.
    /// </summary>
    public string? CartellaLocale { get; set; }

    /// <summary>
    /// La stessa cartella vista da dentro il container SQL Server (bind mount).
    /// </summary>
    public string CartellaContainer { get; set; } = "/var/opt/mssql/backup";

    /// <summary>
    /// Cartella sincronizzata nel cloud; di default LifeCoreBackup in Google Drive per desktop (macOS)
    /// o ~/GoogleDrive/LifeCoreBackup sincronizzata con rclone (Linux).
    /// </summary>
    public string? CartellaCloud { get; set; }

    /// <summary>
    /// Password di cifratura dei backup nel cloud (user-secrets).
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Permette di ripristinare un backup cifrato senza file .mac (quelli creati prima dell'audit S-04).
    /// Da attivare solo per il tempo del ripristino: senza MAC un file alterato non si riconosce.
    /// </summary>
    public bool AccettaSenzaMac { get; set; }

    public int ConservaLocali { get; set; } = 10;

    public int ConservaCloud { get; set; } = 30;
}
