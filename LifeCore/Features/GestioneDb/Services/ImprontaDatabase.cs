using System.Data.Common;
using LifeCore.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.GestioneDb.Services;

/// <summary>
/// Legge dal database l'impronta del contenuto (scripts/sql/impronta.sql, incluso nell'assembly)
/// e qualche informazione generale.
/// </summary>
public class ImprontaDatabase(AppDbContext db)
{
    private static readonly Lazy<string> Query = new(() =>
    {
        using var stream = typeof(ImprontaDatabase).Assembly.GetManifestResourceStream("LifeCore.impronta.sql")
                           ?? throw new InvalidOperationException("scripts/sql/impronta.sql non è incluso nell'assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    public virtual async Task<List<ImprontaTabella>> LeggiAsync(CancellationToken ct)
    {
        var risultato = new List<ImprontaTabella>();

        await EseguiAsync(Query.Value, async reader =>
        {
            while (await reader.ReadAsync(ct))
                risultato.Add(new ImprontaTabella(reader.GetString(0), reader.GetInt64(1), Convert.ToInt64(reader.GetValue(2))));
        }, ct);

        return risultato;
    }

    /// <summary>
    /// Spazio occupato dai file del database, in MB.
    /// </summary>
    public virtual async Task<decimal> DimensioneMbAsync(CancellationToken ct)
    {
        decimal mb = 0;

        await EseguiAsync("SELECT CAST(SUM(size) * 8 / 1024.0 AS decimal(18, 1)) FROM sys.database_files", async reader =>
        {
            if (await reader.ReadAsync(ct) && !reader.IsDBNull(0))
                mb = reader.GetDecimal(0);
        }, ct);

        return mb;
    }

    public virtual Task<DateOnly?> UltimoMovimentoAsync(CancellationToken ct) =>
        db.Movimenti.MaxAsync(m => (DateOnly?)m.Data, ct);

    private async Task EseguiAsync(string sql, Func<DbDataReader, Task> leggi, CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        var apertaQui = connection.State != System.Data.ConnectionState.Open;

        if (apertaQui)
            await connection.OpenAsync(ct);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;

            await using var reader = await command.ExecuteReaderAsync(ct);
            await leggi(reader);
        }
        finally
        {
            if (apertaQui)
                await connection.CloseAsync();
        }
    }
}
