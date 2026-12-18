using LifeCore.Data;
using LifeCore.Features.GestioneDb.Services;
using LifeCoreTests.Features.Movimenti;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace LifeCoreTests.Migrations;

/// <summary>
/// Verifica le migrations applicate all'avvio dell'API, con SQL Server e migrations finti.
/// </summary>
public class MigrazioniAllAvvioTests : IAsyncDisposable
{
    private const string CopiaAttesa = "/var/opt/mssql/backup/LifeCoreDb_2026-11-01_2330_pre-migrations.bak";

    private readonly AppDbContext db = MovimentiTestDb.Crea();
    private readonly Mock<SqlServerRipristino> server;
    private readonly Mock<MigrazioniAllAvvio> migrazioni;
    private readonly List<string> passi = [];

    public MigrazioniAllAvvioTests()
    {
        server = new Mock<SqlServerRipristino>(db);
        server.SetupGet(s => s.NomeDatabase).Returns("LifeCoreDb");
        server.Setup(s => s.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string file, CancellationToken _) => passi.Add($"backup {file}"))
            .Returns(Task.CompletedTask);

        CartelleBackup cartelle = new(
            Mock.Of<IOptionsMonitor<OpzioniBackup>>(o => o.CurrentValue == new OpzioniBackup()),
            Mock.Of<IHostEnvironment>());

        FakeTimeProvider time = new(new DateTimeOffset(2026, 11, 1, 23, 30, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);

        migrazioni = new Mock<MigrazioniAllAvvio>(db, server.Object, cartelle, time, NullLogger<MigrazioniAllAvvio>.Instance)
        {
            CallBase = true
        };

        migrazioni.Setup(m => m.MigraAsync(It.IsAny<CancellationToken>()))
            .Callback(() => passi.Add("migra"))
            .Returns(Task.CompletedTask);
    }

    public ValueTask DisposeAsync() => db.DisposeAsync();

    private void Imposta(string[] mancanti, string[] applicate)
    {
        migrazioni.Setup(m => m.MancantiAsync(It.IsAny<CancellationToken>())).ReturnsAsync(mancanti);
        migrazioni.Setup(m => m.ApplicateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(applicate);
    }

    /// <summary>
    /// Verifica che senza migrations mancanti non succeda niente: né copia né migrazione.
    /// </summary>
    [Fact]
    public async Task NessunaMancante_NonFaNiente()
    {
        Imposta([], ["20261022144533_AddRoundUp"]);

        await migrazioni.Object.ApplicaAsync(CancellationToken.None);

        Assert.Empty(passi);
    }

    /// <summary>
    /// Verifica che con migrations mancanti venga fatta prima la copia di sicurezza, poi la migrazione.
    /// </summary>
    [Fact]
    public async Task Mancanti_CopiaDiSicurezzaPrimaDellaMigrazione()
    {
        Imposta(["20261101195414_AddContiDeposito"], ["20261022144533_AddRoundUp"]);

        await migrazioni.Object.ApplicaAsync(CancellationToken.None);

        Assert.Equal([$"backup {CopiaAttesa}", "migra"], passi);
    }

    /// <summary>
    /// Verifica che dopo un ripristino si migri senza copia di sicurezza: i dati sono nel backup appena ripristinato.
    /// </summary>
    [Fact]
    public async Task DopoUnRipristino_MigraSenzaCopia()
    {
        Imposta(["20261207215737_CandidatureSchedaDiario"], ["20261103111546_AddLibrettoVeicolo"]);

        await migrazioni.Object.ApplicaAsync(CancellationToken.None, copiaDiSicurezza: false);

        Assert.Equal(["migra"], passi);
    }

    /// <summary>
    /// Verifica che su un database nuovo (nessuna migration applicata) si migri senza copia di sicurezza.
    /// </summary>
    [Fact]
    public async Task DatabaseNuovo_MigraSenzaCopia()
    {
        Imposta(["20260928192543_Iniziale"], []);

        await migrazioni.Object.ApplicaAsync(CancellationToken.None);

        Assert.Equal(["migra"], passi);
    }

    /// <summary>
    /// Verifica che se la copia di sicurezza fallisce le migrations non vengano applicate
    /// e l'errore dica quali mancavano e come applicarle a mano.
    /// </summary>
    [Fact]
    public async Task CopiaFallita_NonMigra()
    {
        Imposta(["20261101195414_AddContiDeposito"], ["20261022144533_AddRoundUp"]);
        server.Setup(s => s.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("cartella non montata"));

        var errore = await Assert.ThrowsAsync<InvalidOperationException>(() => migrazioni.Object.ApplicaAsync(CancellationToken.None));

        Assert.Contains("20261101195414_AddContiDeposito", errore.Message);
        Assert.Contains("dotnet ef database update", errore.Message);
        Assert.Equal("cartella non montata", errore.InnerException!.Message);
        Assert.DoesNotContain("migra", passi);
    }

    /// <summary>
    /// Verifica che le copie di sicurezza non contino come backup.
    /// </summary>
    [Fact]
    public void CopieDiSicurezza_NonSonoBackup()
    {
        Assert.True(CartelleBackup.CopiaDiSicurezza("LifeCoreDb_2026-11-01_2330_pre-migrations.bak"));
        Assert.True(CartelleBackup.CopiaDiSicurezza("LifeCoreDb_2026-11-01_2330_pre-restore.bak"));
        Assert.False(CartelleBackup.CopiaDiSicurezza("LifeCoreDb_2026-11-01_2322_pc-mac.bak"));
    }
}
