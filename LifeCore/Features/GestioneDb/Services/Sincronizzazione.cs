namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Esito del confronto tra il database di questo computer e l'ultimo backup nel cloud.
/// </summary>
public enum StatoSincronizzazione
{
    /// <summary>Google Drive (o la cartella cloud) non è disponibile.</summary>
    CloudNonDisponibile,

    /// <summary>Nel cloud non c'è ancora nessun backup.</summary>
    NessunBackupCloud,

    /// <summary>L'ultimo backup nel cloud contiene gli stessi dati del database.</summary>
    Allineato,

    /// <summary>Questo database ha dati nuovi: va fatto un backup.</summary>
    CloudIndietro,

    /// <summary>Nel cloud c'è un backup più recente, fatto da un altro computer: va ripristinato.</summary>
    CloudPiuRecente,

    /// <summary>Dati cambiati sia qui sia sull'altro computer dall'ultimo allineamento.</summary>
    Divergenti,

    /// <summary>Dati diversi, ma non si sa da quale parte siano cambiati (manca l'ultimo allineamento).</summary>
    DaVerificare
}

/// <summary>
/// Ultimo momento in cui questo computer era sicuramente allineato con un backup:
/// dopo un backup fatto qui o dopo un ripristino. Salvato in DBBackup/sincronizzazione.json
/// (dall'app e dagli script), quindi è diverso su ogni computer.
/// </summary>
public record UltimoAllineamento(string Fonte, string File, DateTimeOffset Data, List<ImprontaTabella> Tabelle)
{
    public const string NomeFile = "sincronizzazione.json";
}

/// <summary>
/// Differenza di righe in una tabella tra il database e l'ultimo backup nel cloud.
/// </summary>
public record DifferenzaTabella(string Tabella, long RigheDatabase, long RigheCloud);

/// <summary>
/// Esito del confronto, con le tabelle diverse.
/// </summary>
public record EsitoSincronizzazione(StatoSincronizzazione Stato, List<DifferenzaTabella> Differenze);

/// <summary>
/// Confronta il database con l'ultimo backup nel cloud e con l'ultimo allineamento di questo computer.
/// </summary>
public static class CalcoloSincronizzazione
{
    /// <summary>
    /// Confronta il database con l'ultimo backup nel cloud e dice se serve un backup o un ripristino.
    /// </summary>
    /// <param name="database">Impronta attuale del database.</param>
    /// <param name="ultimoCloud">Manifest del backup più recente nel cloud, di qualunque computer.</param>
    /// <param name="allineamento">Ultimo allineamento di questo computer, se noto.</param>
    /// <param name="cloudDisponibile">La cartella cloud esiste.</param>
    /// <param name="computer">Nome di questo computer.</param>
    public static EsitoSincronizzazione Calcola(
        List<ImprontaTabella> database,
        ManifestBackup? ultimoCloud,
        UltimoAllineamento? allineamento,
        bool cloudDisponibile,
        string computer)
    {
        if (!cloudDisponibile)
            return new(StatoSincronizzazione.CloudNonDisponibile, []);

        if (ultimoCloud is null)
            return new(StatoSincronizzazione.NessunBackupCloud, []);

        var differenze = Differenze(database, ultimoCloud.Tabelle);

        if (Uguali(database, ultimoCloud.Tabelle))
            return new(StatoSincronizzazione.Allineato, []);

        if (allineamento is null)
        {
            // L'ultimo backup nel cloud l'ha fatto questo computer: le modifiche sono successive.
            return new(
                ultimoCloud.Computer == computer ? StatoSincronizzazione.CloudIndietro : StatoSincronizzazione.DaVerificare,
                differenze);
        }

        var cambiatoQui = !Uguali(database, allineamento.Tabelle);
        var cambiatoNelCloud = !Uguali(ultimoCloud.Tabelle, allineamento.Tabelle);

        var stato = (cambiatoQui, cambiatoNelCloud) switch
        {
            (true, true) => StatoSincronizzazione.Divergenti,
            (false, true) => StatoSincronizzazione.CloudPiuRecente,
            _ => StatoSincronizzazione.CloudIndietro
        };

        return new(stato, differenze);
    }

    /// <summary>
    /// Due impronte sono uguali se hanno le stesse tabelle con le stesse righe e lo stesso checksum.
    /// </summary>
    /// <remarks>
    /// Le tabelle vuote contano come assenti: un backup fatto prima che una tabella esistesse
    /// (es. aggiunta da una nuova versione) resta uguale finché la tabella non contiene dati.
    /// </remarks>
    public static bool Uguali(IEnumerable<ImprontaTabella> a, IEnumerable<ImprontaTabella> b) =>
        ConDati(a).SequenceEqual(ConDati(b));

    private static IEnumerable<ImprontaTabella> ConDati(IEnumerable<ImprontaTabella> tabelle) =>
        tabelle.Where(t => t.Righe > 0).OrderBy(t => t.Tabella);

    private static List<DifferenzaTabella> Differenze(List<ImprontaTabella> database, List<ImprontaTabella> cloud)
    {
        var nelCloud = cloud.ToDictionary(t => t.Tabella);

        return database
            .Where(t => nelCloud.TryGetValue(t.Tabella, out var c) ? c != t : t.Righe > 0)
            .Select(t => new DifferenzaTabella(
                t.Tabella,
                t.Righe,
                nelCloud.TryGetValue(t.Tabella, out var c) ? c.Righe : 0))
            .ToList();
    }
}
