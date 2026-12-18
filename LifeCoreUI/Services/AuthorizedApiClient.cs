using System.Net.Http.Headers;

namespace LifeCoreUI.Services;

/// <summary>
/// Esegue richieste HTTP autenticate usando il token
/// del circuito Blazor corrente.
/// </summary>
public class AuthorizedApiClient(
    HttpClient http,
    TokenService tokenService)
{
    /// <summary>
    /// Invia una richiesta HTTP aggiungendo il token Bearer.
    /// </summary>
    public async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken ct = default)
    {
        var token = tokenService.GetValidToken();

        if (string.IsNullOrWhiteSpace(token))
        {
            request.Dispose();

            throw new UnauthorizedAccessException(
                "Sessione scaduta. Effettua nuovamente il login.");
        }

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await http.SendAsync(request, ct);
    }
}