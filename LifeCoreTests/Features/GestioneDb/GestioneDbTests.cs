using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Controllers;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.GestioneDb.Queries;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Workers;
using LifeCoreTests.BackgroundJobs;
using LifeCoreTests.Features.Movimenti;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace LifeCoreTests.Features.GestioneDb;

public class GestioneDbTests : IDisposable
{
    private readonly string radice = Directory.CreateTempSubdirectory("lifecore-gestionedb").FullName;

    private string Locale => Path.Join(radice, "DBBackup");
    private string Cloud => Path.Join(radice, "Drive", CartelleBackup.NomeCartellaCloud);

    public GestioneDbTests()
    {
        Directory.CreateDirectory(Locale);
        Directory.CreateDirectory(Cloud);
    }

    public void Dispose() => Directory.Delete(radice, recursive: true);

    private CartelleBackup Cartelle(string? password = "password-di-prova", bool accettaSenzaMac = false) =>
        new(new Monitor(new OpzioniBackup { CartellaLocale = Locale, CartellaCloud = Cloud, Password = password, AccettaSenzaMac = accettaSenzaMac }), new Ambiente(radice));

    private static List<ImprontaTabella> Dati(long movimenti) => [new("Movimenti", movimenti, movimenti * 7)];

    private static async Task CreaBackupAsync(string cartella, string nome, string computer, List<ImprontaTabella> tabelle, DateTimeOffset creato)
    {
        await File.WriteAllTextAsync(Path.Join(cartella, nome), "dati");
        var bak = nome.Replace(".enc", "");
        await new ManifestBackup(1, bak, computer, "Linux", "app", creato, tabelle)
            .SalvaAsync(Path.Join(cartella, ManifestBackup.NomePer(bak)), CancellationToken.None);
    }

    #region Cartelle e manifest

    /// <summary>
    /// Verifica l'elenco dei backup: dal più recente, con manifest, data dal nome se manca,
    /// esclusi quelli di sicurezza dei ripristini.
    /// </summary>
    [Fact]
    public async Task Elenca_OrdinaLeggeManifestEIgnoraPreRestore()
    {
        await CreaBackupAsync(Locale, "LifeCoreDb_2026-10-20_1000.bak", "pc-mac", Dati(1), new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero));
        await File.WriteAllTextAsync(Path.Join(Locale, "LifeCoreDb_2026-10-21_0900.bak"), "senza manifest");
        await File.WriteAllTextAsync(Path.Join(Locale, "LifeCoreDb_2026-10-22_0900_pre-restore.bak"), "sicurezza");

        var elenco = await Cartelle().ElencaAsync(Locale, ".bak", CancellationToken.None);

        Assert.Equal(["LifeCoreDb_2026-10-21_0900.bak", "LifeCoreDb_2026-10-20_1000.bak"], elenco.Select(f => f.Nome));
        Assert.Null(elenco[0].Manifest);
        Assert.Equal(new DateTime(2026, 10, 21, 9, 0, 0), elenco[0].Data.DateTime);
        Assert.Equal("pc-mac", elenco[1].Manifest!.Computer);

        Assert.Empty(await Cartelle().ElencaAsync(Path.Join(radice, "inesistente"), ".bak", CancellationToken.None));
    }

    /// <summary>
    /// Verifica che il nome dei nuovi backup contenga il computer (ripulito), così due computer
    /// con un backup nello stesso minuto non scrivono lo stesso file nel cloud,
    /// e che la data si legga ancora dal nome.
    /// </summary>
    [Fact]
    public async Task NomeBackup_ConIlComputerELaDataLeggibile()
    {
        var data = new DateTimeOffset(2026, 10, 25, 15, 49, 33, TimeSpan.FromHours(1));

        var mac = CartelleBackup.NomeBackup("LifeCoreDb", data, "pc-mac");
        var linux = CartelleBackup.NomeBackup("LifeCoreDb", data, "pc-linux.local");

        Assert.Equal("LifeCoreDb_2026-10-25_1549_pc-mac.bak", mac);
        Assert.Equal("LifeCoreDb_2026-10-25_1549_pc-linux-local.bak", linux);

        await File.WriteAllTextAsync(Path.Join(Locale, linux), "senza manifest");

        var letto = Assert.Single(await Cartelle().ElencaAsync(Locale, ".bak", CancellationToken.None));
        Assert.Equal(new DateTime(2026, 10, 25, 15, 49, 0), letto.Data.DateTime);
    }

    /// <summary>
    /// Verifica nomi dei manifest, salvataggio dell'allineamento e cartella locale di default.
    /// </summary>
    [Fact]
    public async Task ManifestEAllineamento()
    {
        Assert.Equal("LifeCoreDb_2026-10-22_1800.manifest.json", ManifestBackup.NomePer("LifeCoreDb_2026-10-22_1800.bak.enc"));

        var cartelle = Cartelle();
        Assert.Null(await cartelle.LeggiAllineamentoAsync(CancellationToken.None));

        await cartelle.SalvaAllineamentoAsync(new UltimoAllineamento("ripristino", "x.bak", DateTimeOffset.Now, Dati(3)), CancellationToken.None);
        var letto = await cartelle.LeggiAllineamentoAsync(CancellationToken.None);

        Assert.Equal("ripristino", letto!.Fonte);
        Assert.Equal(Dati(3), letto.Tabelle);

        await File.WriteAllTextAsync(Path.Join(Locale, UltimoAllineamento.NomeFile), "{ non json");
        Assert.Null(await cartelle.LeggiAllineamentoAsync(CancellationToken.None));

        var predefinita = new CartelleBackup(new Monitor(new OpzioniBackup()), new Ambiente(Path.Join(radice, "LifeCore")));
        Assert.Equal(Path.Join(radice, "DBBackup"), predefinita.CartellaLocale);
    }

    /// <summary>
    /// Verifica la cartella cloud di default: Google Drive per desktop (macOS) prima,
    /// poi ~/GoogleDrive/LifeCoreBackup di rclone (Linux), ma solo se esiste già.
    /// </summary>
    [Fact]
    public void CartellaCloudPredefinita_MacPoiRclone()
    {
        var home = Path.Join(radice, "home");
        Directory.CreateDirectory(home);
        Assert.Null(CartelleBackup.CartellaCloudPredefinita(home));

        // Solo ~/GoogleDrive, senza LifeCoreBackup: la prima sincronizzazione non è ancora avvenuta.
        var rclone = Path.Join(home, "GoogleDrive", CartelleBackup.NomeCartellaCloud);
        Directory.CreateDirectory(Path.GetDirectoryName(rclone)!);
        Assert.Null(CartelleBackup.CartellaCloudPredefinita(home));

        Directory.CreateDirectory(rclone);
        Assert.Equal(rclone, CartelleBackup.CartellaCloudPredefinita(home));

        var mac = Path.Join(home, "Library", "CloudStorage", "GoogleDrive-io@example.com", "Il mio Drive");
        Directory.CreateDirectory(mac);
        Assert.Equal(Path.Join(mac, CartelleBackup.NomeCartellaCloud), CartelleBackup.CartellaCloudPredefinita(home));
    }

    /// <summary>
    /// Verifica l'ultima sincronizzazione di rclone: assente con Google Drive per desktop,
    /// altrimenti la data del file che il servizio aggiorna.
    /// </summary>
    [Fact]
    public void UltimaSincronizzazioneCloud_DalFileDiRclone()
    {
        var cartelle = Cartelle();
        Assert.Null(cartelle.UltimaSincronizzazioneCloud);

        var file = Path.Join(Cloud, CartelleBackup.NomeFileSincronizzazione);
        File.WriteAllText(file, "");
        var data = new DateTime(2026, 10, 25, 14, 30, 0);
        File.SetLastWriteTime(file, data);

        Assert.Equal(data, cartelle.UltimaSincronizzazioneCloud!.Value.DateTime);
    }

    #endregion

    #region Stato

    /// <summary>
    /// Verifica lo stato della pagina: backup locali e nel cloud, l'altro computer
    /// ricostruito dal suo backup più recente e il cloud più recente di questo database.
    /// </summary>
    [Fact]
    public async Task Stato_RiconosceLAltroComputerEIlCloudPiuRecente()
    {
        await CreaBackupAsync(Locale, "LifeCoreDb_2026-10-20_1000.bak", "pc-mac", Dati(5), new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero));
        await CreaBackupAsync(Cloud, "LifeCoreDb_2026-10-20_1000.bak.enc", "pc-mac", Dati(5), new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero));
        await CreaBackupAsync(Cloud, "LifeCoreDb_2026-10-21_1000.bak.enc", "Linux-PC", Dati(4), new DateTimeOffset(2026, 10, 21, 10, 0, 0, TimeSpan.Zero));
        await CreaBackupAsync(Cloud, "LifeCoreDb_2026-10-22_1000.bak.enc", "Linux-PC", Dati(9), new DateTimeOffset(2026, 10, 22, 10, 0, 0, TimeSpan.Zero));

        var cartelle = Cartelle();
        await cartelle.SalvaAllineamentoAsync(new UltimoAllineamento("backup", "LifeCoreDb_2026-10-20_1000.bak", DateTimeOffset.Now, Dati(5)), CancellationToken.None);

        await using AppDbContext db = MovimentiTestDb.Crea();
        Mock<ImprontaDatabase> impronta = new(db);
        impronta.Setup(i => i.LeggiAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Dati(5));
        impronta.Setup(i => i.DimensioneMbAsync(It.IsAny<CancellationToken>())).ReturnsAsync(12.5m);
        impronta.Setup(i => i.UltimoMovimentoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new DateOnly(2026, 10, 20));

        BackgroundJobRegistry registry = new();
        registry.Register(DatabaseBackupWorker.JobId, "Database Backup", "Backup", TimeSpan.FromHours(24));
        registry.Enable(DatabaseBackupWorker.JobId);

        var stato = await new GetStatoGestioneDbHandler(cartelle, impronta.Object, new ControlloSincronizzazione(cartelle, impronta.Object), registry)
            .Handle(new GetStatoGestioneDbQuery(), CancellationToken.None);

        Assert.Equal(StatoSincronizzazione.CloudPiuRecente, stato.Sincronizzazione.Stato);
        Assert.Equal("LifeCoreDb_2026-10-22_1000.bak.enc", stato.Sincronizzazione.UltimoCloud!.Nome);
        Assert.Equal([new DifferenzaTabella("Movimenti", 5, 9)], stato.Sincronizzazione.Differenze);

        Assert.Single(stato.BackupLocali);
        Assert.Equal(3, stato.BackupCloud.Count);
        Assert.True(stato.Configurazione.PasswordConfigurata);
        Assert.True(stato.Automatico.Abilitato);
        Assert.Equal(12.5m, stato.Database.DimensioneMb);

        // L'altro computer compare una volta sola, con il suo backup più recente;
        // questo computer no (il nome di prova "Linux-PC" è diverso da quello vero).
        var altro = Assert.Single(stato.AltriComputer, a => a.Computer == "Linux-PC");
        Assert.Equal("LifeCoreDb_2026-10-22_1000.bak.enc", altro.UltimoBackup.Nome);
    }

    /// <summary>
    /// Verifica quando i job devono fermarsi: senza backup nel cloud mai (e senza leggere il database),
    /// con un backup più recente di un altro computer sì, una volta allineati di nuovo no.
    /// </summary>
    [Fact]
    public async Task ModificheSospese_SoloSeIlCloudHaUnaVersioneDiversa()
    {
        var cartelle = Cartelle();

        await using AppDbContext db = MovimentiTestDb.Crea();
        Mock<ImprontaDatabase> impronta = new(db);
        impronta.Setup(i => i.LeggiAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Dati(4));

        ControlloSincronizzazione controllo = new(cartelle, impronta.Object);

        Assert.Null(await controllo.ModificheSospeseAsync(CancellationToken.None));
        impronta.Verify(i => i.LeggiAsync(It.IsAny<CancellationToken>()), Times.Never);

        await cartelle.SalvaAllineamentoAsync(new UltimoAllineamento("ripristino", "LifeCoreDb_2026-10-24_0958.bak.enc", DateTimeOffset.Now, Dati(4)), CancellationToken.None);
        await CreaBackupAsync(Cloud, "LifeCoreDb_2026-10-24_0958.bak.enc", "pc-mac", Dati(4), new DateTimeOffset(2026, 10, 24, 9, 58, 0, TimeSpan.Zero));
        Assert.Null(await controllo.ModificheSospeseAsync(CancellationToken.None));

        await CreaBackupAsync(Cloud, "LifeCoreDb_2026-10-25_1526.bak.enc", "pc-mac", Dati(6), new DateTimeOffset(2026, 10, 25, 15, 26, 0, TimeSpan.Zero));
        Assert.Equal(StatoSincronizzazione.CloudPiuRecente, await controllo.ModificheSospeseAsync(CancellationToken.None));

        Assert.True(ControlloSincronizzazione.Sospende(StatoSincronizzazione.Divergenti));
        Assert.True(ControlloSincronizzazione.Sospende(StatoSincronizzazione.DaVerificare));
        Assert.False(ControlloSincronizzazione.Sospende(StatoSincronizzazione.CloudIndietro));
        Assert.False(ControlloSincronizzazione.Sospende(StatoSincronizzazione.CloudNonDisponibile));
    }

    /// <summary>
    /// Verifica la sincronizzazione chiesta dall'app: senza il file di rclone (macOS, Google Drive per desktop)
    /// non fa niente; con rclone avvia il servizio di systemd e riporta l'errore se fallisce.
    /// </summary>
    [Fact]
    public async Task SincronizzazioneDrive_SoloDoveCeRclone()
    {
        Mock<SincronizzazioneDrive> sincronizzazione = new(Cartelle(), NullLogger<SincronizzazioneDrive>.Instance);
        sincronizzazione.Setup(s => s.EseguiAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((0, ""));

        Assert.Equal(new EsitoSincronizzazioneDrive(false, null), await sincronizzazione.Object.SincronizzaAsync(CancellationToken.None));
        sincronizzazione.Verify(s => s.EseguiAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()), Times.Never);

        await File.WriteAllTextAsync(Path.Join(Cloud, CartelleBackup.NomeFileSincronizzazione), "");

        Assert.Equal(new EsitoSincronizzazioneDrive(true, null), await sincronizzazione.Object.SincronizzaAsync(CancellationToken.None));
        sincronizzazione.Verify(s => s.EseguiAsync(
            "systemctl",
            It.Is<string[]>(a => a.SequenceEqual(new[] { "--user", "start", SincronizzazioneDrive.Servizio })),
            It.IsAny<CancellationToken>()));

        sincronizzazione.Setup(s => s.EseguiAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, "Job for lifecore-drive-sync.service failed."));

        var fallita = await sincronizzazione.Object.SincronizzaAsync(CancellationToken.None);
        Assert.False(fallita.Eseguita);
        Assert.Equal("Job for lifecore-drive-sync.service failed.", fallita.Errore);

        GestioneDbController controller = new(Mock.Of<ISender>(), Mock.Of<IBackgroundJobRunner>(), new BackgroundJobRegistry());
        var risposta = Assert.IsType<OkObjectResult>((await controller.Sincronizza(sincronizzazione.Object, CancellationToken.None)).Result);
        Assert.Equal(fallita, risposta.Value);
    }

    #endregion

    #region Ripristino

    private const string BackupMac = "LifeCoreDb_2026-10-25_1526.bak.enc";

    private static readonly string[] JobFermati = [RicorrenzeWorker.JobId, DatabaseBackupWorker.JobId, LogCleanupWorker.JobId];

    /// <summary>
    /// Servizio di ripristino con SQL Server finto, alle 16:00 del 25/10 (UTC).
    /// </summary>
    /// <summary>
    /// Ordine dei passi del ripristino: ripristino, migrations, impronta.
    /// </summary>
    private readonly List<string> passiRipristino = [];

    private (RipristinoService Servizio, Mock<SqlServerRipristino> Server, BackgroundJobRegistry Registry) Ripristino(AppDbContext db, bool accettaSenzaMac = false)
    {
        Mock<SqlServerRipristino> server = new(db);
        server.SetupGet(s => s.NomeDatabase).Returns("LifeCoreDb");

        Mock<ImprontaDatabase> impronta = new(db);
        impronta.Setup(i => i.LeggiAsync(It.IsAny<CancellationToken>()))
            .Callback(() => passiRipristino.Add("impronta"))
            .ReturnsAsync(Dati(6));

        BackgroundJobRegistry registry = new();
        foreach (var id in JobFermati)
            registry.Register(id, id, id, TimeSpan.FromHours(1));

        FakeTimeProvider time = new(new DateTimeOffset(2026, 10, 25, 16, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);

        // Il backup ripristinato viene da una versione più vecchia: manca una migration.
        Mock<MigrazioniAllAvvio> migrazioni = new(db, server.Object, Cartelle(), time, NullLogger<MigrazioniAllAvvio>.Instance) { CallBase = true };
        migrazioni.Setup(m => m.MancantiAsync(It.IsAny<CancellationToken>())).ReturnsAsync(["20261207215737_CandidatureSchedaDiario"]);
        migrazioni.Setup(m => m.ApplicateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(["20261103111546_AddLibrettoVeicolo"]);
        migrazioni.Setup(m => m.MigraAsync(It.IsAny<CancellationToken>()))
            .Callback(() => passiRipristino.Add("migrations"))
            .Returns(Task.CompletedTask);

        return (new RipristinoService(Cartelle(accettaSenzaMac: accettaSenzaMac), server.Object, migrazioni.Object, impronta.Object, registry, time, NullLogger<RipristinoService>.Instance), server, registry);
    }

    private async Task CreaBackupCifratoAsync(string contenuto, bool conMac = true)
    {
        var originale = Path.Join(radice, "originale.bak");
        await File.WriteAllTextAsync(originale, contenuto);
        var cifrato = Path.Join(Cloud, BackupMac);
        await CifraturaBackup.CifraAsync(originale, cifrato, "password-di-prova", CancellationToken.None);

        if (conMac)
            await CifraturaBackup.ScriviMacAsync(cifrato, cifrato + CifraturaBackup.EstensioneMac, "password-di-prova", CancellationToken.None);

        var bak = BackupMac.Replace(".enc", "");
        await new ManifestBackup(1, bak, "pc-mac", "macOS", "job", new DateTimeOffset(2026, 10, 25, 15, 26, 0, TimeSpan.Zero), Dati(6))
            .SalvaAsync(Path.Join(Cloud, ManifestBackup.NomePer(bak)), CancellationToken.None);
    }

    /// <summary>
    /// Verifica il ripristino completo: copia di sicurezza prima, poi ripristino del backup decifrato
    /// nella cartella montata con i job fermi, migrations mancanti e impronta; alla fine il file decifrato
    /// sparisce, i job ripartono e l'allineamento punta al backup ripristinato.
    /// </summary>
    [Fact]
    public async Task Ripristino_CopiaDiSicurezzaDecifraERipristina()
    {
        await CreaBackupCifratoAsync("dati del Mac");

        await using AppDbContext db = MovimentiTestDb.Crea();
        var (servizio, server, registry) = Ripristino(db);
        var decifrato = Path.Join(Locale, "restore_20261025_160000.bak");

        string? contenutoRipristinato = null;
        var jobFermiDurante = false;

        server.Setup(s => s.RipristinaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                contenutoRipristinato = File.ReadAllText(decifrato);
                jobFermiDurante = registry.GetAll().All(j => j.IsRunning);
                passiRipristino.Add("ripristino");
            })
            .Returns(Task.CompletedTask);

        var esito = await servizio.RipristinaAsync(BackupMac, CancellationToken.None);

        Assert.Equal(new EsitoRipristino(BackupMac, "LifeCoreDb_2026-10-25_1600_pre-restore.bak"), esito);
        server.Verify(s => s.BackupAsync("/var/opt/mssql/backup/LifeCoreDb_2026-10-25_1600_pre-restore.bak", It.IsAny<CancellationToken>()));
        server.Verify(s => s.RipristinaAsync("/var/opt/mssql/backup/restore_20261025_160000.bak", It.IsAny<CancellationToken>()));

        // Le migrations mancanti del backup più vecchio, prima dell'impronta che legge le tabelle nuove;
        // una sola copia di sicurezza, quella di prima del ripristino.
        Assert.Equal(["ripristino", "migrations", "impronta"], passiRipristino);
        server.Verify(s => s.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);

        Assert.Equal("dati del Mac", contenutoRipristinato);
        Assert.True(jobFermiDurante);
        Assert.False(File.Exists(decifrato));
        Assert.All(registry.GetAll(), j => Assert.False(j.IsRunning));

        var allineamento = await Cartelle().LeggiAllineamentoAsync(CancellationToken.None);
        Assert.Equal("ripristino", allineamento!.Fonte);
        Assert.Equal(BackupMac, allineamento.File);
        Assert.Equal(Dati(6), allineamento.Tabelle);
    }

    /// <summary>
    /// Verifica che un backup illeggibile non tocchi il database: niente copia di sicurezza né ripristino,
    /// nessun file decifrato rimasto e job di nuovo liberi.
    /// </summary>
    [Fact]
    public async Task Ripristino_BackupIlleggibile_NonToccaIlDatabase()
    {
        // MAC valido su un file che non è un backup: passa la verifica di integrità, fallisce la decifratura.
        var cifrato = Path.Join(Cloud, BackupMac);
        await File.WriteAllTextAsync(cifrato, "non è un backup cifrato");
        await CifraturaBackup.ScriviMacAsync(cifrato, cifrato + CifraturaBackup.EstensioneMac, "password-di-prova", CancellationToken.None);

        await using AppDbContext db = MovimentiTestDb.Crea();
        var (servizio, server, registry) = Ripristino(db);

        var errore = await Assert.ThrowsAsync<InvalidOperationException>(() => servizio.RipristinaAsync(BackupMac, CancellationToken.None));

        Assert.Contains("password sbagliata o file danneggiato", errore.Message);
        server.Verify(s => s.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        server.Verify(s => s.RipristinaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(Directory.GetFiles(Locale, "restore_*"));
        Assert.All(registry.GetAll(), j => Assert.False(j.IsRunning));
    }

    /// <summary>
    /// Verifica l'integrità prima del ripristino (audit S-04): un backup senza .mac o alterato
    /// non arriva a SQL Server; senza .mac passa solo con Backup:AccettaSenzaMac.
    /// </summary>
    [Fact]
    public async Task Ripristino_MacMancanteOAlterato_NonToccaIlDatabase()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        await CreaBackupCifratoAsync("dati del Mac", conMac: false);
        var (servizio, server, registry) = Ripristino(db);

        var mancante = await Assert.ThrowsAsync<InvalidOperationException>(() => servizio.RipristinaAsync(BackupMac, CancellationToken.None));
        Assert.Contains("Backup:AccettaSenzaMac", mancante.Message);

        await CreaBackupCifratoAsync("dati del Mac");
        var cifrato = Path.Join(Cloud, BackupMac);
        var contenuto = await File.ReadAllBytesAsync(cifrato);
        contenuto[^1] ^= 0x01;
        await File.WriteAllBytesAsync(cifrato, contenuto);

        var alterato = await Assert.ThrowsAsync<InvalidOperationException>(() => servizio.RipristinaAsync(BackupMac, CancellationToken.None));
        Assert.Contains("Verifica di integrità", alterato.Message);

        server.Verify(s => s.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        server.Verify(s => s.RipristinaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.All(registry.GetAll(), j => Assert.False(j.IsRunning));
    }

    /// <summary>
    /// Verifica che con Backup:AccettaSenzaMac un vecchio backup senza .mac si ripristini.
    /// </summary>
    [Fact]
    public async Task Ripristino_SenzaMacConOptOut_Ripristina()
    {
        await CreaBackupCifratoAsync("dati vecchi", conMac: false);

        await using AppDbContext db = MovimentiTestDb.Crea();
        var (servizio, server, _) = Ripristino(db, accettaSenzaMac: true);

        await servizio.RipristinaAsync(BackupMac, CancellationToken.None);

        server.Verify(s => s.RipristinaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifica i rifiuti: un file che non è tra i backup del cloud (anche con un percorso)
    /// e un job già in esecuzione, che lascia liberi gli altri job.
    /// </summary>
    [Fact]
    public async Task Ripristino_RifiutaFileSconosciutiEJobInCorso()
    {
        await CreaBackupCifratoAsync("dati del Mac");

        await using AppDbContext db = MovimentiTestDb.Crea();
        var (servizio, server, registry) = Ripristino(db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => servizio.RipristinaAsync("LifeCoreDb_2026-01-01_0000.bak.enc", CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => servizio.RipristinaAsync($"../Drive/{CartelleBackup.NomeCartellaCloud}/{BackupMac}", CancellationToken.None));

        registry.TryStart(DatabaseBackupWorker.JobId);

        await Assert.ThrowsAsync<RipristinoInConflittoException>(() => servizio.RipristinaAsync(BackupMac, CancellationToken.None));

        Assert.False(registry.GetAll().Single(j => j.Id == RicorrenzeWorker.JobId).IsRunning);
        server.Verify(s => s.RipristinaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifica gli esiti del pulsante "Ripristina": 200 con l'esito, 409 se un job è in corso, 500 con il motivo.
    /// </summary>
    [Fact]
    public async Task Controller_Ripristina_RestituisceEsito()
    {
        await CreaBackupCifratoAsync("dati del Mac");

        await using AppDbContext db = MovimentiTestDb.Crea();
        var (servizio, _, registry) = Ripristino(db);
        GestioneDbController controller = new(Mock.Of<ISender>(), Mock.Of<IBackgroundJobRunner>(), registry);

        var ok = Assert.IsType<OkObjectResult>(await controller.Ripristina(new RichiestaRipristino(BackupMac), servizio, CancellationToken.None));
        Assert.Equal(BackupMac, Assert.IsType<EsitoRipristino>(ok.Value).File);

        var errore = Assert.IsType<ObjectResult>(await controller.Ripristina(new RichiestaRipristino("inesistente.bak.enc"), servizio, CancellationToken.None));
        Assert.Equal(StatusCodes.Status500InternalServerError, errore.StatusCode);

        registry.TryStart(RicorrenzeWorker.JobId);
        Assert.IsType<ConflictObjectResult>(await controller.Ripristina(new RichiestaRipristino(BackupMac), servizio, CancellationToken.None));
    }

    #endregion

    #region Worker e controller

    /// <summary>
    /// Verifica che il backup automatico parta se non ce n'è mai stato uno riuscito
    /// (qui fallisce perché il database in memoria non sa fare BACKUP, e viene registrato)
    /// e non parta se l'ultimo riuscito è recente.
    /// </summary>
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task Worker_EsegueSoloSeLUltimoBackupEVecchio(bool backupRecente, int tentativiAttesi)
    {
        await using JobsTestServices servizi = new();
        servizi.Registra(DatabaseBackupWorker.JobId, TimeSpan.FromHours(24));

        if (backupRecente)
        {
            await servizi.DbAsync(async db =>
            {
                db.BackgroundJobExecutions.Add(new BackgroundJobExecution
                {
                    JobId = DatabaseBackupWorker.JobId,
                    StartedAt = servizi.Time.GetUtcNow().AddHours(-2),
                    CompletedAt = servizi.Time.GetUtcNow().AddHours(-2),
                    Success = true
                });
                return await db.SaveChangesAsync();
            });
        }

        DatabaseBackupWorker worker = new(
            servizi.Provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<DatabaseBackupWorker>.Instance,
            servizi.Time,
            servizi.Registry);

        await worker.StartAsync(CancellationToken.None);

        var limite = DateTime.UtcNow.AddSeconds(10);
        while (backupRecente ? DateTime.UtcNow < limite.AddSeconds(-9.5) : await FallitiAsync(servizi) < 1)
        {
            Assert.True(DateTime.UtcNow < limite, "Il worker non ha fatto in tempo.");
            await Task.Delay(20);
        }

        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(tentativiAttesi, await FallitiAsync(servizi));
    }

    private static Task<int> FallitiAsync(JobsTestServices servizi) =>
        servizi.DbAsync(db => db.BackgroundJobExecutions.CountAsync(e => e.Success == false));

    /// <summary>
    /// Verifica gli esiti del pulsante "Esegui backup": 204, 409 se già in corso, 500 con il motivo.
    /// </summary>
    [Fact]
    public async Task Controller_EseguiBackup_RestituisceEsito()
    {
        BackgroundJobRegistry registry = new();
        registry.Register(DatabaseBackupWorker.JobId, "Database Backup", "Backup", TimeSpan.FromHours(24));

        Mock<IBackgroundJobRunner> runner = new();
        GestioneDbController controller = new(Mock.Of<ISender>(), runner.Object, registry);

        Assert.IsType<NoContentResult>(await controller.EseguiBackup(CancellationToken.None));

        runner.Setup(r => r.RunAsync(DatabaseBackupWorker.JobId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("cartella non montata"));

        var errore = Assert.IsType<ObjectResult>(await controller.EseguiBackup(CancellationToken.None));
        Assert.Equal(500, errore.StatusCode);
        Assert.Equal("cartella non montata", Assert.IsType<ProblemDetails>(errore.Value).Detail);

        registry.TryStart(DatabaseBackupWorker.JobId);
        Assert.IsType<ConflictObjectResult>(await controller.EseguiBackup(CancellationToken.None));
    }

    #endregion

    private sealed class Monitor(OpzioniBackup valore) : IOptionsMonitor<OpzioniBackup>
    {
        public OpzioniBackup CurrentValue => valore;
        public OpzioniBackup Get(string? name) => valore;
        public IDisposable? OnChange(Action<OpzioniBackup, string?> listener) => null;
    }

    private sealed class Ambiente(string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "LifeCore";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
