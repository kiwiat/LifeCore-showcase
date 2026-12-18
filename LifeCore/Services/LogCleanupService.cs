using LifeCore.Data;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Services;

/// <summary>
/// Gestisce la pulizia dei log applicativi obsoleti.
/// </summary>
public class LogCleanupService(
    AppDbContext db,
    ILogger<LogCleanupService> logger,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Elimina i log con data precedente a sette giorni rispetto alla data corrente.
    /// </summary>
    /// <param name="ct">Token utilizzato per annullare l'operazione.</param>
    public async Task PulisciLogAsync(CancellationToken ct)
    {
        var limite = timeProvider.GetLocalNow().DateTime.AddDays(-7);

        var logsDaEliminare = await db.Logs
            .Where(l => l.TimeStamp < limite)
            .ToListAsync(ct);

        db.Logs.RemoveRange(logsDaEliminare);

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Pulizia log completata. Rimossi i log precedenti a {Limite}.",
            limite);
    }
}