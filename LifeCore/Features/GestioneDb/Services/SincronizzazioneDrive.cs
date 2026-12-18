using System.ComponentModel;
using System.Diagnostics;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Esito di una sincronizzazione chiesta dall'app.
/// </summary>
/// <param name="Eseguita">La cartella cloud è stata sincronizzata ora con Drive.</param>
/// <param name="Errore">Perché la sincronizzazione non è riuscita.</param>
public record EsitoSincronizzazioneDrive(bool Eseguita, string? Errore);

/// <summary>
/// Sincronizza subito la cartella cloud con Drive, dove serve farlo dall'app.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Linux: la cartella la tiene allineata rclone, con un timer di systemd ogni 5 minuti
/// (scripts/systemd). Si avvia subito lo stesso servizio: la configurazione di rclone resta in un posto solo
/// e rclone stesso impedisce due sincronizzazioni insieme.</item>
/// <item>macOS: Google Drive per desktop sincronizza da solo, non c'è niente da fare.</item>
/// </list>
/// Si riconosce dal file che il servizio aggiorna dopo ogni sincronizzazione (<see cref="CartelleBackup.NomeFileSincronizzazione"/>):
/// esiste solo dove rclone è configurato.
/// </remarks>
public class SincronizzazioneDrive(CartelleBackup cartelle, ILogger<SincronizzazioneDrive> logger)
{
    public const string Servizio = "lifecore-drive-sync.service";

    private static readonly TimeSpan Limite = TimeSpan.FromMinutes(2);

    public async Task<EsitoSincronizzazioneDrive> SincronizzaAsync(CancellationToken ct)
    {
        if (cartelle.UltimaSincronizzazioneCloud is null)
            return new EsitoSincronizzazioneDrive(false, null);

        // "start" di un servizio oneshot aspetta che abbia finito, e fallisce se rclone fallisce.
        var (codice, errore) = await EseguiAsync("systemctl", ["--user", "start", Servizio], ct);

        if (codice == 0)
            return new EsitoSincronizzazioneDrive(true, null);

        logger.LogWarning("Sincronizzazione con Drive non riuscita ({Codice}): {Errore}", codice, errore);

        return new EsitoSincronizzazioneDrive(false,
            string.IsNullOrEmpty(errore) ? $"systemctl ha restituito {codice} (journalctl --user -u {Servizio})." : errore);
    }

    /// <summary>
    /// Esegue un programma e ne restituisce codice di uscita ed errori. Virtuale per i test.
    /// </summary>
    public virtual async Task<(int Codice, string Errore)> EseguiAsync(string programma, string[] argomenti, CancellationToken ct)
    {
        var avvio = new ProcessStartInfo(programma, argomenti)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(Limite);

        try
        {
            using var processo = Process.Start(avvio)
                                 ?? throw new InvalidOperationException($"{programma} non è partito.");

            var errore = processo.StandardError.ReadToEndAsync(limite.Token);

            try
            {
                await processo.WaitForExitAsync(limite.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                processo.Kill(entireProcessTree: true);
                return (-1, $"La sincronizzazione con Drive non è finita entro {Limite.TotalMinutes:0} minuti.");
            }

            return (processo.ExitCode, (await errore).Trim());
        }
        catch (Win32Exception ex)
        {
            return (-1, $"{programma} non disponibile: {ex.Message}");
        }
    }
}
