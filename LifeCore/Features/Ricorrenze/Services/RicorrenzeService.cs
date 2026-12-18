using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Ricorrenze.Services;

/// <summary>
/// Esito di una generazione delle ricorrenze.
/// </summary>
/// <param name="MovimentiRegistrati">Movimenti registrati dalle ricorrenze automatiche.</param>
/// <param name="DaConfermare">Proposte create per le ricorrenze da confermare.</param>
public record EsitoGenerazione(int MovimentiRegistrati, int DaConfermare);

/// <summary>
/// Genera i movimenti delle ricorrenze arrivati a scadenza.
/// </summary>
/// <remarks>
/// Recupera anche le scadenze passate: se l'applicazione resta spenta
/// per settimane, alla prima esecuzione registra tutto con la data giusta.
/// Può essere eseguito quante volte si vuole senza creare doppioni,
/// perché ogni ricorrenza tiene il conto delle scadenze già elaborate.
/// </remarks>
public class RicorrenzeService(AppDbContext db, TimeProvider timeProvider)
{
    /// <summary>
    /// Elabora le scadenze fino a oggi di tutte le ricorrenze attive.
    /// </summary>
    public async Task<EsitoGenerazione> GeneraAsync(CancellationToken ct)
    {
        var ricorrenze = await db.Ricorrenze
            .Where(r => r.Attiva)
            .ToListAsync(ct);

        return await GeneraAsync(ricorrenze, ct);
    }

    /// <summary>
    /// Elabora le scadenze fino a oggi di una sola ricorrenza
    /// (usato subito dopo la creazione o la modifica).
    /// </summary>
    public async Task<EsitoGenerazione> GeneraAsync(Ricorrenza ricorrenza, CancellationToken ct)
    {
        return await GeneraAsync([ricorrenza], ct);
    }

    private async Task<EsitoGenerazione> GeneraAsync(
        List<Ricorrenza> ricorrenze,
        CancellationToken ct)
    {
        var oggi = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var registrati = 0;
        var daConfermare = 0;

        foreach (var ricorrenza in ricorrenze)
        {
            ricorrenza.Attiva = true;

            while (true)
            {
                var data = ricorrenza.ProssimaData();

                if (data is null)
                {
                    ricorrenza.Attiva = false;
                    break;
                }

                if (data > oggi)
                    break;

                var occorrenza = ricorrenza.OccorrenzeGenerate + 1;
                var descrizione = Descrizione(ricorrenza, occorrenza);

                if (ricorrenza.Automatica)
                {
                    Movimento movimento = new()
                    {
                        Tipo = ricorrenza.Tipo,
                        Data = data.Value,
                        Importo = ricorrenza.Importo,
                        Descrizione = descrizione,
                        CategoriaId = ricorrenza.CategoriaId,
                        Note = ricorrenza.Note,
                        Origine = OrigineMovimento.Ricorrenza,
                        RicorrenzaId = ricorrenza.Id,
                        Occorrenza = occorrenza,
                        ContoId = ricorrenza.ContoId,
                        ContoDestinazioneId = ricorrenza.ContoDestinazioneId
                    };

                    movimento.ImpostaPagamentoCarta(ricorrenza.ApplicaRoundUp, ricorrenza.ApplicaSaveback);
                    db.Movimenti.Add(movimento);

                    registrati++;
                }
                else
                {
                    db.MovimentiDaConfermare.Add(new MovimentoDaConfermare
                    {
                        RicorrenzaId = ricorrenza.Id,
                        Occorrenza = occorrenza,
                        Data = data.Value,
                        Tipo = ricorrenza.Tipo,
                        Importo = ricorrenza.Importo,
                        Descrizione = descrizione,
                        CategoriaId = ricorrenza.CategoriaId,
                        Note = ricorrenza.Note,
                        ApplicaRoundUp = ricorrenza.ApplicaRoundUp,
                        ApplicaSaveback = ricorrenza.ApplicaSaveback,
                        ContoId = ricorrenza.ContoId,
                        ContoDestinazioneId = ricorrenza.ContoDestinazioneId
                    });

                    daConfermare++;
                }

                ricorrenza.OccorrenzeGenerate = occorrenza;
            }
        }

        await db.SaveChangesAsync(ct);

        return new EsitoGenerazione(registrati, daConfermare);
    }

    /// <summary>
    /// Le ricorrenze con un numero di scadenze (le rate) riportano
    /// a che punto si è, ad esempio "Rata lavatrice (3/10)".
    /// </summary>
    private static string Descrizione(Ricorrenza ricorrenza, int occorrenza) =>
        ricorrenza.NumeroOccorrenze.HasValue
            ? $"{ricorrenza.Descrizione} ({occorrenza}/{ricorrenza.NumeroOccorrenze})"
            : ricorrenza.Descrizione;
}
