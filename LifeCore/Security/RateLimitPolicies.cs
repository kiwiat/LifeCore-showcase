namespace LifeCore.Security;

/// <summary>
/// Nomi delle policy di rate limiting dell'API.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Tentativi di login per indirizzo IP.
    /// </summary>
    public const string Login = "login";
}
