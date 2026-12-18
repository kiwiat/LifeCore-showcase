using System.Data;
using LifeCore.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Comandi SQL Server del ripristino, gli stessi di scripts/db-restore.sh.
/// I percorsi sono quelli visti dal container (cartella di backup montata).
/// </summary>
public class SqlServerRipristino(AppDbContext db)
{
    /// <summary>
    /// Un ripristino può durare più dei 30 secondi di default dei comandi.
    /// </summary>
    private const int TimeoutSecondi = 600;

    public virtual string NomeDatabase => db.Database.GetDbConnection().Database;

    /// <summary>
    /// Backup completo del database attuale (copia di sicurezza prima del ripristino).
    /// </summary>
    public virtual async Task BackupAsync(string fileNelContainer, CancellationToken ct)
    {
        var database = NomeDatabase;

        db.Database.SetCommandTimeout(TimeoutSecondi);

        await db.Database.ExecuteSqlAsync(
            $"BACKUP DATABASE {database} TO DISK = {fileNelContainer} WITH INIT, COMPRESSION, CHECKSUM;",
            ct);
    }

    /// <summary>
    /// Sostituisce il database con il backup: verifica il file, chiude le connessioni aperte
    /// (anche quelle dell'app) e ripristina i file di dati e log nelle cartelle di default del server.
    /// </summary>
    /// <remarks>
    /// Si lavora da master: non si può ripristinare un database a cui si è collegati.
    /// </remarks>
    public virtual async Task RipristinaAsync(string fileNelContainer, CancellationToken ct)
    {
        var database = NomeDatabase;

        var stringa = new SqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            InitialCatalog = "master",
            Pooling = false
        };

        await using var connessione = new SqlConnection(stringa.ConnectionString);
        await connessione.OpenAsync(ct);

        await EseguiAsync(connessione, "RESTORE VERIFYONLY FROM DISK = @file;", ct, ("@file", fileNelContainer));

        var (dati, log) = await FileLogiciAsync(connessione, fileNelContainer, ct);
        var (cartellaDati, cartellaLog) = await CartelleServerAsync(connessione, ct);

        try
        {
            await EseguiAsync(connessione,
                """
                DECLARE @singolo nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE;';

                IF DB_ID(@db) IS NOT NULL
                    EXEC (@singolo);

                RESTORE DATABASE @db FROM DISK = @file
                WITH REPLACE, RECOVERY,
                     MOVE @dati TO @fileDati,
                     MOVE @log TO @fileLog;
                """,
                ct,
                ("@db", database),
                ("@file", fileNelContainer),
                ("@dati", dati),
                ("@fileDati", cartellaDati + database + ".mdf"),
                ("@log", log),
                ("@fileLog", cartellaLog + database + "_log.ldf"));
        }
        finally
        {
            // Anche se il ripristino fallisce, il database non deve restare in modalità utente singolo.
            // EXEC accetta solo testo e variabili, non funzioni: il comando si compone prima.
            await EseguiAsync(connessione,
                """
                DECLARE @multi nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET MULTI_USER;';

                IF DB_ID(@db) IS NOT NULL
                    EXEC (@multi);
                """,
                CancellationToken.None,
                ("@db", database));
        }

        // Le connessioni nel pool puntano al database sostituito e sono state chiuse dal server.
        SqlConnection.ClearAllPools();
    }

    /// <summary>
    /// Nomi logici dei file di dati e di log contenuti nel backup.
    /// </summary>
    private static async Task<(string Dati, string Log)> FileLogiciAsync(SqlConnection connessione, string file, CancellationToken ct)
    {
        string? dati = null, log = null;

        await using var comando = Comando(connessione, "RESTORE FILELISTONLY FROM DISK = @file;", ("@file", file));
        await using var reader = await comando.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            var nome = reader.GetString(reader.GetOrdinal("LogicalName"));

            switch (reader.GetString(reader.GetOrdinal("Type")))
            {
                case "D": dati ??= nome; break;
                case "L": log ??= nome; break;
            }
        }

        return dati is not null && log is not null
            ? (dati, log)
            : throw new InvalidOperationException("Impossibile leggere i file contenuti nel backup.");
    }

    /// <summary>
    /// Cartelle di default di dati e log del server, con il separatore finale.
    /// </summary>
    private static async Task<(string Dati, string Log)> CartelleServerAsync(SqlConnection connessione, CancellationToken ct)
    {
        await using var comando = Comando(connessione,
            "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000)), CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000));");
        await using var reader = await comando.ExecuteReaderAsync(ct);

        await reader.ReadAsync(ct);

        return (reader.GetString(0), reader.GetString(1));
    }

    private static async Task EseguiAsync(SqlConnection connessione, string sql, CancellationToken ct, params (string Nome, string Valore)[] parametri)
    {
        await using var comando = Comando(connessione, sql, parametri);
        await comando.ExecuteNonQueryAsync(ct);
    }

    private static SqlCommand Comando(SqlConnection connessione, string sql, params (string Nome, string Valore)[] parametri)
    {
        var comando = new SqlCommand(sql, connessione) { CommandTimeout = TimeoutSecondi };

        foreach (var (nome, valore) in parametri)
            comando.Parameters.Add(nome, SqlDbType.NVarChar, 4000).Value = valore;

        return comando;
    }
}
