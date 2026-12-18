using LifeCore.Features.GestioneDb.Services;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Data;

/// <summary>
/// Applica all'avvio dell'API le migrations mancanti, dopo un backup di sicurezza del database.
/// </summary>
/// <remarks>
/// Con più computer è facile fare un pull con migrations nuove e dimenticare <c>dotnet ef database update</c>:
/// il codice nuovo cercherebbe tabelle e colonne che non esistono. Gira prima dei job e del seeder.
/// Se il backup di sicurezza non riesce le migrations non vengono applicate e l'API non parte:
/// meglio fermarsi che modificare lo schema senza poter tornare indietro.
/// Si disattiva con <c>Migrazioni:AllAvvio = false</c> (per esempio nei test che avviano l'API).
/// Si usa anche dopo un ripristino dalla pagina (<see cref="LifeCore.Features.GestioneDb.Services.RipristinoService"/>):
/// un backup fatto con una versione più vecchia non ha le tabelle nuove.
/// </remarks>
public class MigrazioniAllAvvio(
    AppDbContext db,
    SqlServerRipristino server,
    CartelleBackup cartelle,
    TimeProvider timeProvider,
    ILogger<MigrazioniAllAvvio> logger)
{
    public const string Impostazione = "Migrazioni:AllAvvio";

    /// <summary>
    /// Applica le migrations in sospeso, facendo prima una copia di sicurezza del database.
    /// </summary>
    /// <param name="copiaDiSicurezza">
    /// <see langword="false"/> dopo un ripristino: i dati sono già nel backup appena ripristinato.
    /// </param>
    public async Task ApplicaAsync(CancellationToken ct, bool copiaDiSicurezza = true)
    {
        var mancanti = (await MancantiAsync(ct)).ToList();

        if (mancanti.Count == 0)
            return;

        // Su un database nuovo (o non ancora creato) non c'è niente da salvare.
        if (copiaDiSicurezza && (await ApplicateAsync(ct)).Any())
        {
            var copia = $"{server.NomeDatabase}_{timeProvider.GetLocalNow():yyyy-MM-dd_HHmm}_pre-migrations.bak";

            logger.LogInformation("Migrations da applicare: copia di sicurezza in {Copia}.", copia);

            try
            {
                await server.BackupAsync($"{cartelle.Opzioni.CartellaContainer.TrimEnd('/')}/{copia}", ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new InvalidOperationException(
                    $"Copia di sicurezza prima delle migrations ({string.Join(", ", mancanti)}) non riuscita, " +
                    "migrations non applicate. Risolvere il problema oppure applicarle a mano con " +
                    "'dotnet ef database update --project LifeCore'.",
                    ex);
            }
        }

        logger.LogInformation("Applicazione delle migrations: {Migrations}.", string.Join(", ", mancanti));

        await MigraAsync(ct);

        logger.LogInformation("Migrations applicate.");
    }

    // Virtuali per i test: le migrations sono per SQL Server e non girano sui database dei test.

    public virtual Task<IEnumerable<string>> MancantiAsync(CancellationToken ct) =>
        db.Database.GetPendingMigrationsAsync(ct);

    public virtual Task<IEnumerable<string>> ApplicateAsync(CancellationToken ct) =>
        db.Database.GetAppliedMigrationsAsync(ct);

    public virtual Task MigraAsync(CancellationToken ct) =>
        db.Database.MigrateAsync(ct);
}
