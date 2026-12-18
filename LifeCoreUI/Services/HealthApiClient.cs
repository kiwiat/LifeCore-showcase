using System.Net.Http.Json;

namespace LifeCoreUI.Services;

/// <summary>
/// Rappresenta lo stato generale della piattaforma.
/// </summary>
/// <param name="Status">Stato generale della piattaforma.</param>
/// <param name="Checks">Stato dei singoli controlli.</param>
public record HealthStatusDto(
    string Status,
    Dictionary<string, HealthCheckDto> Checks);

/// <summary>
/// Rappresenta il risultato di un singolo Health Check.
/// </summary>
/// <param name="Status">Stato del controllo.</param>
/// <param name="Description">Descrizione fornita dal controllo.</param>
/// <param name="DurationMs">Durata del controllo in millisecondi.</param>
public record HealthCheckDto(
    string Status,
    string? Description,
    double DurationMs);

/// <summary>
/// Client per il sistema di Health Checks di LifeCore.
/// </summary>
/// <param name="api">Client per le richieste HTTP autenticate.</param>
public class HealthApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Recupera lo stato di salute della piattaforma.
    /// </summary>
    /// <param name="ct">Token per annullare la richiesta.</param>
    /// <returns>Stato di salute della piattaforma.</returns>
    public async Task<HealthStatusDto?> GetHealthAsync(
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "health");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<HealthStatusDto>(
                cancellationToken: ct);
    }
}