using LifeCore.BackgroundJobs.DatabaseBackup.Services;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Data;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace LifeCoreTests.BackgroundJobs;

/// <summary>
/// Servizi dei background job su un database in memoria condiviso tra gli scope,
/// come succede nell'applicazione con SQL Server.
/// </summary>
internal sealed class JobsTestServices : IAsyncDisposable
{
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero));

    public BackgroundJobRegistry Registry { get; } = new();

    public ServiceProvider Provider { get; }

    /// <summary>
    /// Prepara i servizi dei job su un database in memoria.
    /// </summary>
    /// <param name="sostituisci">Registrazioni aggiuntive, per sostituire un servizio con uno che fallisce.</param>
    public JobsTestServices(Action<IServiceCollection>? sostituisci = null)
    {
        Time.SetLocalTimeZone(TimeZoneInfo.Utc);

        var databaseName = Guid.NewGuid().ToString();
        ServiceCollection services = new();

        services.AddLogging();
        services.AddSingleton<TimeProvider>(Time);
        services.AddSingleton<IBackgroundJobRegistry>(Registry);
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(databaseName));
        services.AddScoped<IBackgroundJobExecutionService, BackgroundJobExecutionService>();
        services.AddScoped<LogCleanupService>();
        services.AddScoped<RicorrenzeService>();
        services.AddScoped<DatabaseBackupService>();
        services.AddScoped<ImprontaDatabase>();
        services.AddScoped<ControlloSincronizzazione>();
        services.AddSingleton<CartelleBackup>();
        services.AddSingleton<IHostEnvironment>(new AmbienteDiTest());
        services.Configure<OpzioniBackup>(o => o.CartellaCloud = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString()));
        services.AddScoped<BackgroundJobRunner>();

        sostituisci?.Invoke(services);

        Provider = services.BuildServiceProvider();
    }

    /// <summary>
    /// Esegue un'azione sul database in un nuovo scope.
    /// </summary>
    public async Task<T> DbAsync<T>(Func<AppDbContext, Task<T>> azione)
    {
        await using var scope = Provider.CreateAsyncScope();
        return await azione(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>
    /// Registra un job nel registry, eventualmente abilitato.
    /// </summary>
    public void Registra(string id, TimeSpan intervallo, bool abilitato = true)
    {
        Registry.Register(id, id, id, intervallo);

        if (abilitato)
            Registry.Enable(id);
    }

    /// <summary>
    /// Context già eliminato: ogni accesso al database lancia un'eccezione.
    /// </summary>
    public static AppDbContext DbNonDisponibile()
    {
        AppDbContext db = new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        db.Dispose();
        return db;
    }

    public ValueTask DisposeAsync() => Provider.DisposeAsync();

    private sealed class AmbienteDiTest : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "LifeCore";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
