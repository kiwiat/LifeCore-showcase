namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Confronto tra il database e i backup nel cloud, con i dati da cui è calcolato.
/// </summary>
/// <param name="UltimoCloud">Backup più recente nel cloud con manifest, di qualunque computer.</param>
public record ConfrontoCloud(
    EsitoSincronizzazione Esito,
    List<ImprontaTabella> Tabelle,
    List<FileBackup> Cloud,
    FileBackup? UltimoCloud,
    UltimoAllineamento? Allineamento);

/// <summary>
/// Calcola lo stato di sincronizzazione di questo computer con il cloud,
/// per la pagina Gestione Database e per i job che scrivono nel database.
/// </summary>
public class ControlloSincronizzazione(CartelleBackup cartelle, ImprontaDatabase impronta)
{
    public async Task<ConfrontoCloud> ConfrontaAsync(CancellationToken ct)
    {
        var cartellaCloud = cartelle.CartellaCloud;
        var tabelle = await impronta.LeggiAsync(ct);
        var cloud = await cartelle.ElencaAsync(cartellaCloud, ".bak.enc", ct);
        var allineamento = await cartelle.LeggiAllineamentoAsync(ct);

        var ultimoCloud = cloud.FirstOrDefault(f => f.Manifest is not null);

        var esito = CalcoloSincronizzazione.Calcola(
            tabelle,
            ultimoCloud?.Manifest,
            allineamento,
            cartellaCloud is not null && Directory.Exists(Path.GetDirectoryName(cartellaCloud)),
            CartelleBackup.Computer);

        return new ConfrontoCloud(esito, tabelle, cloud, ultimoCloud, allineamento);
    }

    /// <summary>
    /// Stato per cui i job non devono modificare il database, o <see langword="null"/> se possono.
    /// </summary>
    public async Task<StatoSincronizzazione?> ModificheSospeseAsync(CancellationToken ct)
    {
        // Senza backup nel cloud non c'è nulla da cui restare indietro: il database non serve leggerlo.
        var cloud = await cartelle.ElencaAsync(cartelle.CartellaCloud, ".bak.enc", ct);

        if (!cloud.Any(f => f.Manifest is not null))
            return null;

        var stato = (await ConfrontaAsync(ct)).Esito.Stato;

        return Sospende(stato) ? stato : null;
    }

    /// <summary>
    /// Stati in cui questo computer non è allineato con il cloud e un'altra versione dei dati potrebbe essere quella giusta:
    /// finché non si sceglie (ripristino o backup) le ricorrenze e il backup automatico non scrivono nulla,
    /// altrimenti le due versioni si separano ancora di più.
    /// </summary>
    public static bool Sospende(StatoSincronizzazione stato) =>
        stato is StatoSincronizzazione.CloudPiuRecente
            or StatoSincronizzazione.Divergenti
            or StatoSincronizzazione.DaVerificare;
}
