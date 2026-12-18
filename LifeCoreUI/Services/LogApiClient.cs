using System.Net.Http.Json;
using LifeCoreUI.Models.Logs;

namespace LifeCoreUI.Services;

/// <summary>
/// Client HTTP per il recupero dei log applicativi tramite API.
/// </summary>
/// <param name="api">Client per le richieste HTTP autenticate.</param>
public class LogApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera i log applicativi applicando gli eventuali filtri e ordinamenti.
    /// </summary>
    public async Task<List<LogDto>> GetAsync(
        string? message = null,
        string? level = null,
        string? timestampOrder = null,
        string? durataMsOrder = null,
        CancellationToken ct = default)
    {
        var parameters = new List<string>();

        if (!string.IsNullOrWhiteSpace(message))
            parameters.Add($"message={Uri.EscapeDataString(message)}");

        if (!string.IsNullOrWhiteSpace(level))
            parameters.Add($"level={Uri.EscapeDataString(level)}");

        if (!string.IsNullOrWhiteSpace(timestampOrder))
            parameters.Add($"timestampOrder={Uri.EscapeDataString(timestampOrder)}");

        if (!string.IsNullOrWhiteSpace(durataMsOrder))
            parameters.Add($"durataMsOrder={Uri.EscapeDataString(durataMsOrder)}");

        var url = "api/logs";

        if (parameters.Count > 0)
            url += "?" + string.Join("&", parameters);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            url);

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
                   .ReadFromJsonAsync<List<LogDto>>(
                       cancellationToken: ct)
               ?? [];
    }
}