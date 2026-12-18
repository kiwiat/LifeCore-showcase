using System.Net;
using System.Net.Http.Json;
using LifeCore.Features.GestioneDb.Queries;
using LifeCore.Features.GestioneDb.Services;
using Microsoft.AspNetCore.Mvc;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per la pagina Gestione Database.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class GestioneDbApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Stato di database, backup e sincronizzazione.
    /// </summary>
    public async Task<StatoGestioneDbDto> GetStatoAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/gestione-db/stato");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<StatoGestioneDbDto>(cancellationToken: ct)
               ?? throw new HttpRequestException("Risposta vuota dall'API.");
    }

    /// <summary>
    /// Sincronizza subito la cartella cloud con Drive (solo dove lo fa rclone).
    /// </summary>
    public async Task<EsitoSincronizzazioneDrive> SincronizzaAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/gestione-db/sincronizza");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<EsitoSincronizzazioneDrive>(cancellationToken: ct)
               ?? throw new HttpRequestException("Risposta vuota dall'API.");
    }

    /// <summary>
    /// Esegue subito un backup (locale + copia cifrata nel cloud).
    /// </summary>
    /// <returns>Messaggio di errore, oppure <see langword="null"/> se il backup è riuscito.</returns>
    public async Task<string?> EseguiBackupAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/gestione-db/backup");
        using var response = await api.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return null;

        return await ProblemaAsync(response, ct);
    }

    /// <summary>
    /// Sostituisce il database con un backup cifrato del cloud.
    /// </summary>
    /// <returns>Esito se il ripristino è riuscito, altrimenti il messaggio di errore.</returns>
    public async Task<(EsitoRipristino? Esito, string? Errore)> RipristinaAsync(string file, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/gestione-db/ripristino")
        {
            Content = JsonContent.Create(new RichiestaRipristino(file))
        };
        using var response = await api.SendAsync(request, ct);

        if (response.IsSuccessStatusCode)
            return (await response.Content.ReadFromJsonAsync<EsitoRipristino>(cancellationToken: ct), null);

        return (null, await ProblemaAsync(response, ct));
    }

    private static async Task<string> ProblemaAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: ct);

        return problema?.Detail ?? problema?.Title ?? $"Risposta inattesa dall'API: {(int)response.StatusCode}";
    }
}
