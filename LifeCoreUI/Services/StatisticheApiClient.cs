using System.Net.Http.Json;
using LifeCore.Features.Statistiche.Queries;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per le statistiche su entrate, uscite e risparmio.
/// </summary>
/// <param name="api">Client per l'invio di richieste autenticate.</param>
public class StatisticheApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera le statistiche di un mese; senza parametri quello in corso.
    /// </summary>
    public async Task<StatisticheDto> GetAsync(
        int? anno = null,
        int? mese = null,
        CancellationToken ct = default)
    {
        var url = anno.HasValue && mese.HasValue
            ? $"api/statistiche?Anno={anno}&Mese={mese}"
            : "api/statistiche";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<StatisticheDto>(cancellationToken: ct)
               ?? throw new HttpRequestException("Risposta vuota dall'API.");
    }

    /// <summary>
    /// Recupera tutte le uscite registrate fino a oggi, per categoria e per mese.
    /// </summary>
    public async Task<QuadroSpeseDto> GetQuadroSpeseAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/statistiche/quadro-spese");
        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<QuadroSpeseDto>(cancellationToken: ct)
               ?? throw new HttpRequestException("Risposta vuota dall'API.");
    }
}
