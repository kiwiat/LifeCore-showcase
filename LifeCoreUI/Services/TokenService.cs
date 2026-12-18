using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace LifeCoreUI.Services;

/// <summary>
/// Conserva il token JWT e permette di ripristinarlo
/// dalla sessione del browser.
/// </summary>
public class TokenService(ProtectedSessionStorage storage)
{
    private const string StorageKey = "lifecore_access_token";
    private const string ExpirationKey = "lifecore_token_expiration";

    public string? AccessToken { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public bool HasValidToken =>
        !string.IsNullOrWhiteSpace(AccessToken) &&
        ExpiresAt > DateTimeOffset.UtcNow;

    public async Task SetTokenAsync(
        string accessToken,
        DateTimeOffset expiresAt)
    {
        AccessToken = accessToken;
        ExpiresAt = expiresAt;

        await storage.SetAsync(StorageKey, accessToken);
        await storage.SetAsync(ExpirationKey, expiresAt);
    }

    public async Task RestoreAsync()
    {
        var tokenResult = await storage.GetAsync<string>(StorageKey);
        var expirationResult =
            await storage.GetAsync<DateTimeOffset>(ExpirationKey);

        if (!tokenResult.Success ||
            !expirationResult.Success ||
            string.IsNullOrWhiteSpace(tokenResult.Value) ||
            expirationResult.Value <= DateTimeOffset.UtcNow)
        {
            await ClearAsync();
            return;
        }

        AccessToken = tokenResult.Value;
        ExpiresAt = expirationResult.Value;
    }

    public async Task ClearAsync()
    {
        AccessToken = null;
        ExpiresAt = null;

        await storage.DeleteAsync(StorageKey);
        await storage.DeleteAsync(ExpirationKey);
    }

    public string? GetValidToken()
    {
        if (!HasValidToken)
        {
            AccessToken = null;
            ExpiresAt = null;
            return null;
        }

        return AccessToken;
    }
}