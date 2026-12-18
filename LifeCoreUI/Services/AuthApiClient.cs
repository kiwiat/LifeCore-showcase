namespace LifeCoreUI.Services;

public class AuthApiClient(HttpClient http)
{
    public async Task<LoginResponseDto?> LoginAsync(
        LoginRequestDto request,
        CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync(
            "api/auth/login",
            request,
            ct);

        if (response.StatusCode ==
            System.Net.HttpStatusCode.Unauthorized)
        {
            return null;
        }

        if (response.StatusCode ==
            System.Net.HttpStatusCode.TooManyRequests)
        {
            throw new TroppiTentativiException();
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<LoginResponseDto>(
                cancellationToken: ct);
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(
        string accessToken,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/auth/me");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                accessToken);

        using var response = await http.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<CurrentUserDto>(
                cancellationToken: ct);
    }
}

/// <summary>
/// L'API ha rifiutato il login perché i tentativi recenti sono troppi.
/// </summary>
public class TroppiTentativiException()
    : Exception("Troppi tentativi di accesso. Riprova tra un minuto.");

public record LoginRequestDto(
    string Email,
    string Password);

public record LoginResponseDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string TokenType = "Bearer");

public record CurrentUserDto(
    string UserId,
    string Email,
    IReadOnlyList<string> Roles);