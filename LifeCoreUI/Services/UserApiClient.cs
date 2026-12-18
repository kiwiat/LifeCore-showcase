using System.Net.Http.Json;
using LifeCoreUI.Models.Users;

namespace LifeCoreUI.Services;

/// <summary>
/// Client per la gestione degli utenti tramite API.
/// </summary>
public class UserApiClient(AuthorizedApiClient api)
{
    /// <summary>
    /// Crea un nuovo utente con ruolo Ospite.
    /// </summary>
    public async Task CreateAsync(
        string email,
        string password,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "api/users")
        {
            Content = JsonContent.Create(new
            {
                Email = email,
                Password = password
            })
        };

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }
    
    /// <summary>
    /// Recupera gli utenti applicando filtri e ordinamento.
    /// </summary>
    public async Task<List<UserDto>> GetAllAsync(
        string? ruolo = null,
        string? ricerca = null,
        bool? emailConfermata = null,
        string ordinaPer = "Email",
        string direzione = "Asc",
        CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, string?>
        {
            ["Ruolo"] = ruolo,
            ["Ricerca"] = ricerca,
            ["EmailConfermata"] = emailConfermata?.ToString(),
            ["OrdinaPer"] = ordinaPer,
            ["Direzione"] = direzione
        };

        var query = string.Join(
            "&",
            parameters
                .Where(p => p.Value is not null)
                .Select(p =>
                    $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value!)}"));

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/users?{query}");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<UserDto>>(
                   cancellationToken: ct)
               ?? [];
    }

    /// <summary>
    /// Elimina un utente tramite email.
    /// </summary>
    public async Task DeleteAsync(
        string email,
        CancellationToken ct = default)
    {
        var encodedEmail = Uri.EscapeDataString(email);

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"api/users?email={encodedEmail}");

        using var response = await api.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }
}