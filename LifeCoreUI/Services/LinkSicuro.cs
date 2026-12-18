namespace LifeCoreUI.Services;

/// <summary>
/// Filtra i link salvati prima di metterli in un href (audit S-06).
/// </summary>
public static class LinkSicuro
{
    /// <summary>
    /// Restituisce il link se è un indirizzo assoluto http o https, altrimenti null:
    /// un "javascript:" o "data:" salvato in passato non diventa mai cliccabile.
    /// </summary>
    public static string? Http(string? link) =>
        Uri.TryCreate(link?.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.AbsoluteUri
            : null;
}
