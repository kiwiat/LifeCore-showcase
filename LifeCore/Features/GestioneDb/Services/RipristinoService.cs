using System.Security.Cryptography;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Data;
using LifeCore.Workers;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Richiesta di ripristino dalla pagina Gestione Database.
/// </summary>
/// <param name="File">Nome del backup .bak.enc nella cartella cloud.</param>
public record RichiestaRipristino(string File);

/// <summary>
/// Esito di un ripristino.
/// </summary>
/// <param name="File">Backup ripristinato (nel cloud).</param>
/// <param name="CopiaDiSicurezza">Backup del database sostituito, in DBBackup/.</param>
public record EsitoRipristino(string File, string CopiaDiSicurezza);

/// <summary>
/// Il ripristino non può partire ora: un job sta lavorando sul database.
/// </summary>
public class RipristinoInConflittoException(string message) : InvalidOperationException(message);

/// <summary>
/// Ripristina un backup cifrato del cloud dall'app, come scripts/db-restore.sh:
/// copia di sicurezza del database attuale, decifratura, ripristino, migrations mancanti e nuovo allineamento.
/// </summary>
/// <remarks>
/// Per tutta la durata i job che scrivono nel database restano fermi.
/// Il file decifrato va nella cartella locale, montata nel container, ed è eliminato alla fine.
/// </remarks>
public class RipristinoService(
    CartelleBackup cartelle,
    SqlServerRipristino server,
    MigrazioniAllAvvio migrazioni,
    ImprontaDatabase impronta,
    IBackgroundJobRegistry jobRegistry,
    TimeProvider timeProvider,
    ILogger<RipristinoService> logger)
{
    private static readonly string[] JobDaFermare =
        [RicorrenzeWorker.JobId, DatabaseBackupWorker.JobId, LogCleanupWorker.JobId];

    /// <summary>
    /// Ripristina un backup dal cloud, dopo una copia di sicurezza del database attuale.
    /// </summary>
    /// <param name="nomeFile">Nome di un backup .bak.enc nella cartella cloud.</param>
    /// <exception cref="RipristinoInConflittoException">Un job è in esecuzione.</exception>
    /// <exception cref="InvalidOperationException">Backup non trovato, password mancante o sbagliata.</exception>
    public async Task<EsitoRipristino> RipristinaAsync(string nomeFile, CancellationToken ct)
    {
        var cloud = cartelle.CartellaCloud
                    ?? throw new InvalidOperationException("Google Drive non trovato.");

        if (!cartelle.PasswordConfigurata)
            throw new InvalidOperationException("Password di cifratura non configurata (scripts/set-backup-password.sh).");

        // Il nome arriva dalla pagina: si accetta solo un backup elencato nella cartella cloud.
        var backup = (await cartelle.ElencaAsync(cloud, ".bak.enc", ct)).SingleOrDefault(f => f.Nome == nomeFile)
                     ?? throw new InvalidOperationException($"Backup {nomeFile} non trovato su Drive.");

        var fermati = FermaJob();

        try
        {
            return await RipristinaAsync(backup, ct);
        }
        finally
        {
            foreach (var jobId in fermati)
                jobRegistry.Release(jobId);
        }
    }

    private async Task<EsitoRipristino> RipristinaAsync(FileBackup backup, CancellationToken ct)
    {
        var adesso = timeProvider.GetLocalNow();
        var database = server.NomeDatabase;

        var decifrato = $"restore_{adesso:yyyyMMdd_HHmmss}.bak";
        var locale = Path.Join(cartelle.CartellaLocale, decifrato);
        var sicurezza = $"{database}_{adesso:yyyy-MM-dd_HHmm}_pre-restore.bak";

        try
        {
            await VerificaIntegritaAsync(backup, ct);

            try
            {
                await CifraturaBackup.DecifraAsync(backup.Percorso, locale, cartelle.Opzioni.Password!, ct);
            }
            catch (CryptographicException)
            {
                throw new InvalidOperationException(
                    $"Impossibile decifrare {backup.Nome}: password sbagliata o file danneggiato.");
            }

            await server.BackupAsync(NelContainer(sicurezza), ct);
            await server.RipristinaAsync(NelContainer(decifrato), ct);

            // Un backup fatto da un computer con una versione più vecchia non ha le tabelle nuove:
            // senza migrations l'app, già avviata, cercherebbe tabelle che non ci sono.
            // Nessuna copia di sicurezza: i dati sono nel backup appena ripristinato.
            await migrazioni.ApplicaAsync(ct, copiaDiSicurezza: false);

            // Da qui in poi questo computer è allineato con il backup ripristinato.
            var tabelle = await impronta.LeggiAsync(ct);
            await cartelle.SalvaAllineamentoAsync(new UltimoAllineamento("ripristino", backup.Nome, adesso, tabelle), ct);

            logger.LogInformation(
                "Database ripristinato da {File} (di {Computer}); copia di sicurezza in {Sicurezza}.",
                backup.Nome,
                backup.Manifest?.Computer,
                sicurezza);

            return new EsitoRipristino(backup.Nome, sicurezza);
        }
        finally
        {
            File.Delete(locale);
        }
    }

    /// <summary>
    /// Controlla il MAC prima di decifrare (audit S-04): un file alterato su Drive non arriva a SQL Server.
    /// </summary>
    private async Task VerificaIntegritaAsync(FileBackup backup, CancellationToken ct)
    {
        var esito = await CifraturaBackup.VerificaMacAsync(backup.Percorso, cartelle.Opzioni.Password!, ct);

        switch (esito)
        {
            case EsitoMac.Valido:
                return;

            case EsitoMac.Mancante when cartelle.Opzioni.AccettaSenzaMac:
                logger.LogWarning("Ripristino di {File} senza verifica di integrità (Backup:AccettaSenzaMac).", backup.Nome);
                return;

            case EsitoMac.Mancante:
                throw new InvalidOperationException(
                    $"{backup.Nome} non ha il file .mac, quindi non se ne può verificare l'integrità. " +
                    "Se è un backup precedente a dicembre 2026 e ti fidi della copia, imposta Backup:AccettaSenzaMac=true " +
                    "negli user-secrets per il tempo del ripristino.");

            default:
                throw new InvalidOperationException(
                    $"Verifica di integrità di {backup.Nome} fallita: il file è stato modificato o la password è diversa.");
        }
    }

    /// <summary>
    /// Blocca i job che scrivono nel database; se uno è già in esecuzione rilascia gli altri e rinuncia.
    /// </summary>
    private List<string> FermaJob()
    {
        var fermati = new List<string>();

        foreach (var jobId in JobDaFermare.Where(id => jobRegistry.GetAll().Any(j => j.Id == id)))
        {
            if (jobRegistry.TryStart(jobId))
            {
                fermati.Add(jobId);
                continue;
            }

            foreach (var fermato in fermati)
                jobRegistry.Release(fermato);

            throw new RipristinoInConflittoException($"Il job {jobId} è in esecuzione: riprova tra poco.");
        }

        return fermati;
    }

    private string NelContainer(string nome) => $"{cartelle.Opzioni.CartellaContainer.TrimEnd('/')}/{nome}";
}
