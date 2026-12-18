using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Workers;
using MediatR;

namespace LifeCore.Features.GestioneDb.Queries;

/// <summary>
/// Richiede lo stato completo per la pagina Gestione Database.
/// </summary>
public record GetStatoGestioneDbQuery : IRequest<StatoGestioneDbDto>;

/// <summary>
/// Stato di database, backup e sincronizzazione tra computer.
/// </summary>
public record StatoGestioneDbDto(
    string Computer,
    string Sistema,
    DatabaseDto Database,
    ConfigurazioneBackupDto Configurazione,
    SincronizzazioneDto Sincronizzazione,
    List<FileBackupDto> BackupLocali,
    List<FileBackupDto> BackupCloud,
    List<AltroComputerDto> AltriComputer,
    BackupAutomaticoDto Automatico);

public record DatabaseDto(decimal DimensioneMb, DateOnly? UltimoMovimento, List<ImprontaTabella> Tabelle);

/// <summary>
/// Dove vanno i backup e se la password di cifratura è configurata.
/// </summary>
/// <param name="CartellaCloud">Cartella su Drive; <see langword="null"/> se Drive non è stato trovato.</param>
/// <param name="UltimaSincronizzazione">Ultima sincronizzazione con rclone (Linux); <see langword="null"/> con Google Drive per desktop.</param>
public record ConfigurazioneBackupDto(
    string CartellaLocale,
    string? CartellaCloud,
    bool PasswordConfigurata,
    DateTimeOffset? UltimaSincronizzazione);

/// <summary>
/// Stato dell'allineamento tra questo computer e il cloud.
/// </summary>
/// <param name="UltimoCloud">Backup più recente nel cloud, di qualunque computer.</param>
/// <param name="UltimoAllineamento">Ultimo backup o ripristino fatto su questo computer.</param>
public record SincronizzazioneDto(
    StatoSincronizzazione Stato,
    List<DifferenzaTabella> Differenze,
    FileBackupDto? UltimoCloud,
    UltimoAllineamentoDto? UltimoAllineamento);

public record UltimoAllineamentoDto(string Fonte, string File, DateTimeOffset Data);

/// <summary>
/// Un file di backup con i dati del suo manifest.
/// </summary>
/// <param name="Computer">Computer che ha creato il backup (dal manifest).</param>
/// <param name="Origine">app, job o script (dal manifest).</param>
public record FileBackupDto(string Nome, DateTimeOffset Data, long Dimensione, string? Computer, string? Origine);

/// <summary>
/// Un altro computer che ha fatto backup nel cloud, con il suo backup più recente.
/// </summary>
public record AltroComputerDto(string Computer, string Sistema, FileBackupDto UltimoBackup, List<ImprontaTabella> Tabelle);

public record BackupAutomaticoDto(
    bool Abilitato,
    bool InEsecuzione,
    bool? UltimoEsito,
    DateTimeOffset? UltimaEsecuzione,
    string? UltimoErrore);

/// <summary>
/// Calcola lo stato leggendo database, cartelle dei backup e manifest.
/// </summary>
public class GetStatoGestioneDbHandler(
    CartelleBackup cartelle,
    ImprontaDatabase impronta,
    ControlloSincronizzazione controllo,
    IBackgroundJobRegistry jobRegistry)
    : IRequestHandler<GetStatoGestioneDbQuery, StatoGestioneDbDto>
{
    public async Task<StatoGestioneDbDto> Handle(GetStatoGestioneDbQuery query, CancellationToken ct)
    {
        var computer = CartelleBackup.Computer;
        var cartellaCloud = cartelle.CartellaCloud;

        var locali = await cartelle.ElencaAsync(cartelle.CartellaLocale, ".bak", ct);
        var (esito, tabelle, cloud, ultimoCloud, allineamento) = await controllo.ConfrontaAsync(ct);

        var altri = cloud
            .Where(f => f.Manifest is not null && f.Manifest.Computer != computer)
            .GroupBy(f => f.Manifest!.Computer)
            .Select(g => g.First())
            .Select(f => new AltroComputerDto(f.Manifest!.Computer, f.Manifest.Sistema, Dto(f), f.Manifest.Tabelle))
            .ToList();

        var job = jobRegistry.GetAll().SingleOrDefault(j => j.Id == DatabaseBackupWorker.JobId);

        return new StatoGestioneDbDto(
            computer,
            CartelleBackup.Sistema,
            new DatabaseDto(await impronta.DimensioneMbAsync(ct), await impronta.UltimoMovimentoAsync(ct), tabelle),
            new ConfigurazioneBackupDto(
                cartelle.CartellaLocale,
                cartellaCloud,
                cartelle.PasswordConfigurata,
                cartelle.UltimaSincronizzazioneCloud),
            new SincronizzazioneDto(
                esito.Stato,
                esito.Differenze,
                ultimoCloud is null ? null : Dto(ultimoCloud),
                allineamento is null ? null : new UltimoAllineamentoDto(allineamento.Fonte, allineamento.File, allineamento.Data)),
            locali.Select(Dto).ToList(),
            cloud.Select(Dto).ToList(),
            altri,
            new BackupAutomaticoDto(
                job?.IsEnabled ?? false,
                job?.IsRunning ?? false,
                job?.LastSuccess,
                job?.LastCompletedAt,
                job?.LastError));
    }

    private static FileBackupDto Dto(FileBackup f) =>
        new(f.Nome, f.Data, f.Dimensione, f.Manifest?.Computer, f.Manifest?.Origine);
}
