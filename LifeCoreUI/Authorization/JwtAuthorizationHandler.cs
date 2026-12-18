using System.Net.Http.Headers;
using LifeCoreUI.Services;

namespace LifeCoreUI.Authorization;

/// <summary>
/// Aggiunge il token JWT alle richieste verso l'API.
/// </summary>
public class JwtAuthorizationHandler(
    TokenService tokenService) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (tokenService.HasValidToken)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    tokenService.AccessToken);
        }

        return base.SendAsync(request, cancellationToken);
    }
}