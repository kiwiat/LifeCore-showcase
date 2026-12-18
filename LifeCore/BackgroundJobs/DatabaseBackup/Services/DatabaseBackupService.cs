using System.Security.Cryptography;
using LifeCore.Data;
using LifeCore.Features.GestioneDb.Services;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.BackgroundJobs.DatabaseBackup.Services;

/// <summary>
/// Esito di un backup.
/// </summary>
/// <param name="File">Percorso del backup locale.</param>
/// <param name="FileCloud">Percorso della copia cifrata nel cloud, se è stata fatta.</param>
/// <param name="Avviso">Perché la copia nel cloud non è stata fatta.</param>
public record EsitoBackup(string File, string? FileCloud, string? Avviso);

/// <summary>
/// Backup completo del database, come scripts/db-backup.sh:
/// backup compresso e verificato, manifest con l'impronta, copia cifrata nel cloud verificata,
/// rotazione dei backup vecchi e aggiornamento dell'ultimo allineamento.
/// </summary>
/// <remarks>
/// SQL Server scrive il file nella cartella del container, che deve essere montata
/// sulla cartella locale (DBBackup/): l'app non può copiare file fuori dal container.
/// </remarks>
public class DatabaseBackupService(
    AppDbContext db,
    CartelleBackup cartelle,
    ImprontaDatabase impronta,
    TimeProvider timeProvider,
    ILogger<DatabaseBackupService> logger)
{
    /// <summary>
    /// Crea il backup del database e ne copia una versione cifrata nella cartella cloud.
    /// </summary>
    /// <param name="origine">Chi ha chiesto il backup: "app" (manuale) o "job" (automatico).</param>
    public async Task<EsitoBackup> BackupAsync(string origine, CancellationToken ct)
    {
        var opzioni = cartelle.Opzioni;
        var adesso = timeProvider.GetLocalNow();
        var database = db.Database.GetDbConnection().Database;
        var nome = CartelleBackup.NomeBackup(database, adesso, CartelleBackup.Computer);
        var locale = Path.Join(cartelle.CartellaLocale, nome);
        var nelContainer = $"{opzioni.CartellaContainer.TrimEnd('/')}/{nome}";

        var tabelle = await impronta.LeggiAsync(ct);

        // Nome del database e percorso passano come parametri: BACKUP e RESTORE li accettano.
        await db.Database.ExecuteSqlAsync(
            $"BACKUP DATABASE {database} TO DISK = {nelContainer} WITH INIT, COMPRESSION, CHECKSUM; RESTORE VERIFYONLY FROM DISK = {nelContainer} WITH CHECKSUM;",
            ct);

        if (!File.Exists(locale))
        {
            throw new InvalidOperationException(
                $"Il backup è stato creato nel container ma non compare in {cartelle.CartellaLocale}: " +
                $"la cartella deve essere montata su {opzioni.CartellaContainer} (vedi LifeCore/Docs/Database.md).");
        }

        var manifest = new ManifestBackup(
            1, nome, CartelleBackup.Computer, CartelleBackup.Sistema, origine, adesso, tabelle);

        await manifest.SalvaAsync(Path.Join(cartelle.CartellaLocale, ManifestBackup.NomePer(nome)), ct);
        Ruota(cartelle.CartellaLocale, ".bak", opzioni.ConservaLocali);

        var (fileCloud, avviso) = await CopiaNelCloudAsync(locale, manifest, ct);

        await cartelle.SalvaAllineamentoAsync(new UltimoAllineamento("backup", nome, adesso, tabelle), ct);

        if (avviso is not null)
            logger.LogWarning("Backup {File} solo locale: {Avviso}", nome, avviso);

        return new EsitoBackup(locale, fileCloud, avviso);
    }

    /// <summary>
    /// Cifra il backup nel cloud. Il file prende il nome definitivo solo dopo aver verificato
    /// che si decifri identico all'originale: Drive non carica mai una copia illeggibile.
    /// </summary>
    private async Task<(string? File, string? Avviso)> CopiaNelCloudAsync(
        string locale,
        ManifestBackup manifest,
        CancellationToken ct)
    {
        var cloud = cartelle.CartellaCloud;

        if (cloud is null)
            return (null, "Google Drive non trovato.");

        if (!cartelle.PasswordConfigurata)
            return (null, "password di cifratura non configurata (scripts/set-backup-password.sh).");

        var password = cartelle.Opzioni.Password!;
        Directory.CreateDirectory(cloud);

        var destinazione = Path.Join(cloud, manifest.File + ".enc");
        var parziale = destinazione + ".partial";

        try
        {
            await CifraturaBackup.CifraAsync(locale, parziale, password, ct);

            byte[] atteso;
            await using (var originale = File.OpenRead(locale))
                atteso = await SHA256.HashDataAsync(originale, ct);

            var ottenuto = await CifraturaBackup.HashDecifratoAsync(parziale, password, ct);

            if (!atteso.AsSpan().SequenceEqual(ottenuto))
                throw new InvalidOperationException("La copia cifrata non corrisponde al backup.");

            // Il MAC si calcola sul file definitivo e si scrive dopo: un .mac senza il suo backup
            // non serve, un backup senza .mac si nota al ripristino.
            File.Move(parziale, destinazione, overwrite: true);
            await CifraturaBackup.ScriviMacAsync(destinazione, destinazione + CifraturaBackup.EstensioneMac, password, ct);
        }
        finally
        {
            File.Delete(parziale);
        }

        await manifest.SalvaAsync(Path.Join(cloud, ManifestBackup.NomePer(manifest.File)), ct);
        Ruota(cloud, ".bak.enc", cartelle.Opzioni.ConservaCloud);

        return (destinazione, null);
    }

    /// <summary>
    /// Tiene solo gli ultimi <paramref name="conserva"/> backup (con i loro manifest e MAC).
    /// </summary>
    private static void Ruota(string cartella, string estensione, int conserva)
    {
        var vecchi = new DirectoryInfo(cartella)
            .GetFiles("LifeCoreDb_*" + estensione)
            .Where(f => !CartelleBackup.CopiaDiSicurezza(f.Name))
            .OrderByDescending(f => f.Name)
            .Skip(conserva);

        foreach (var file in vecchi)
        {
            file.Delete();
            File.Delete(file.FullName + CifraturaBackup.EstensioneMac);
            File.Delete(Path.Join(cartella, ManifestBackup.NomePer(file.Name)));
        }
    }
}
