using System.Text.Json;

namespace LifeCoreUI.Services;

/// <summary>
/// Errori che una chiamata all'API può dare e che una pagina deve mostrare invece di bloccarsi:
/// un'eccezione non gestita in un componente Blazor lo ferma, e la pagina resta su "Caricamento...".
/// </summary>
public static class ErroriApi
{
    /// <summary>
    /// Rete o risposta non riuscita, risposta che non si legge, richiesta scaduta.
    /// </summary>
    public static bool Previsto(Exception ex) =>
        ex is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException;
}
