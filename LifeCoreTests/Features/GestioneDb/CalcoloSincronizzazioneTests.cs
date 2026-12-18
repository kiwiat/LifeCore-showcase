using LifeCore.Features.GestioneDb.Services;

namespace LifeCoreTests.Features.GestioneDb;

public class CalcoloSincronizzazioneTests
{
    private static List<ImprontaTabella> Dati(long movimenti, long impronta = 1) =>
    [
        new("Fatture", 2, 10),
        new("Movimenti", movimenti, impronta)
    ];

    private static ManifestBackup Cloud(List<ImprontaTabella> tabelle, string computer = "Linux-PC") =>
        new(1, "LifeCoreDb_2026-10-22_1800.bak", computer, "Linux", "app", DateTimeOffset.Now, tabelle);

    private static UltimoAllineamento Allineamento(List<ImprontaTabella> tabelle) =>
        new("backup", "LifeCoreDb_2026-10-20_1800.bak", DateTimeOffset.Now.AddDays(-2), tabelle);

    private static StatoSincronizzazione Stato(
        List<ImprontaTabella> database, ManifestBackup? cloud, UltimoAllineamento? allineamento, bool cloudDisponibile = true) =>
        CalcoloSincronizzazione.Calcola(database, cloud, allineamento, cloudDisponibile, "pc-mac").Stato;

    [Fact]
    public void CloudNonDisponibileONessunBackup()
    {
        Assert.Equal(StatoSincronizzazione.CloudNonDisponibile, Stato(Dati(5), Cloud(Dati(5)), null, cloudDisponibile: false));
        Assert.Equal(StatoSincronizzazione.NessunBackupCloud, Stato(Dati(5), null, null));
    }

    /// <summary>
    /// Stesse impronte: allineati, qualunque sia l'ultimo allineamento.
    /// </summary>
    [Fact]
    public void StessiDati_Allineato()
    {
        Assert.Equal(StatoSincronizzazione.Allineato, Stato(Dati(5), Cloud(Dati(5)), Allineamento(Dati(3))));
    }

    /// <summary>
    /// Cambiato solo qui dall'ultimo allineamento: il cloud è indietro.
    /// </summary>
    [Fact]
    public void CambiatoSoloQui_CloudIndietro()
    {
        var esito = CalcoloSincronizzazione.Calcola(Dati(7), Cloud(Dati(5)), Allineamento(Dati(5)), true, "pc-mac");

        Assert.Equal(StatoSincronizzazione.CloudIndietro, esito.Stato);
        Assert.Equal([new DifferenzaTabella("Movimenti", 7, 5)], esito.Differenze);
    }

    /// <summary>
    /// Cambiato solo nel cloud (l'altro computer ha fatto un backup): va ripristinato.
    /// </summary>
    [Fact]
    public void CambiatoSoloNelCloud_CloudPiuRecente()
    {
        Assert.Equal(StatoSincronizzazione.CloudPiuRecente, Stato(Dati(5), Cloud(Dati(9)), Allineamento(Dati(5))));
    }

    /// <summary>
    /// Cambiato da entrambe le parti: divergenti. Vale anche se cambia solo il contenuto e non il numero di righe.
    /// </summary>
    [Fact]
    public void CambiatoDaEntrambe_Divergenti()
    {
        Assert.Equal(StatoSincronizzazione.Divergenti, Stato(Dati(6), Cloud(Dati(7)), Allineamento(Dati(5))));
        Assert.Equal(StatoSincronizzazione.Divergenti, Stato(Dati(5, impronta: 2), Cloud(Dati(5, impronta: 3)), Allineamento(Dati(5))));
    }

    /// <summary>
    /// Senza allineamento: se l'ultimo backup nel cloud è di questo computer le modifiche sono qui,
    /// altrimenti non si può sapere.
    /// </summary>
    [Fact]
    public void SenzaAllineamento()
    {
        Assert.Equal(StatoSincronizzazione.CloudIndietro, Stato(Dati(6), Cloud(Dati(5), computer: "pc-mac"), null));
        Assert.Equal(StatoSincronizzazione.DaVerificare, Stato(Dati(6), Cloud(Dati(5)), null));
    }

    /// <summary>
    /// Verifica che una tabella nuova e vuota, assente nei backup più vecchi, non renda diversi i dati.
    /// </summary>
    [Fact]
    public void TabellaNuovaVuota_NonCambiaIlConfronto()
    {
        var conTabellaNuova = Dati(5).Append(new ImprontaTabella("Veicoli", 0, 0)).ToList();

        Assert.Equal(StatoSincronizzazione.Allineato, Stato(conTabellaNuova, Cloud(Dati(5)), null));
        Assert.True(CalcoloSincronizzazione.Uguali(conTabellaNuova, Dati(5)));
    }
}
