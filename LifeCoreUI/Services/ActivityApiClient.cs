using System.Net.Http.Json;
using LifeCore.Features.AttivitaRecenti.DTOs;

namespace LifeCoreUI.Services;

/// <summary>
/// Client per il recupero delle attività recenti di LifeCore.
/// </summary>
/// <param name="api">
/// Client HTTP per l'invio di richieste autenticate.
/// </param>
public class ActivityApiClient(
    AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera le attività recenti della piattaforma.
    /// </summary>
    /// <param name="limit">
    /// Numero massimo di attività da recuperare.
    /// </param>
    /// <param name="ct">
    /// Token per annullare l'operazione.
    /// </param>
    /// <returns>Elenco delle attività recenti.</returns>
    public async Task<List<RecentActivityDto>> GetRecentAsync(
        int limit = 10,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/activity/recent?limit={limit}");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
                   .ReadFromJsonAsync<List<RecentActivityDto>>(
                       cancellationToken: ct)
               ?? [];
    }
}