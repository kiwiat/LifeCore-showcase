namespace LifeCore.Security;

/// <summary>
/// Intestazioni HTTP di sicurezza comuni a tutte le risposte (audit S-12).
/// </summary>
public static class SecurityHeadersExtensions
{
    /// <summary>
    /// Content-Security-Policy dell'API: risponde solo JSON, quindi niente frame, plugin o form.
    /// </summary>
    public const string ContentSecurityPolicy =
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    /// <summary>
    /// Aggiunge le intestazioni prima che la risposta parta.
    /// </summary>
    /// <param name="app">Pipeline dell'applicazione.</param>
    /// <param name="contentSecurityPolicy">CSP da usare; quella dell'API se non indicata.</param>
    public static IApplicationBuilder UseSecurityHeaders(
        this IApplicationBuilder app,
        string contentSecurityPolicy = ContentSecurityPolicy)
    {
        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;

                // Swagger UI (solo in sviluppo) ha bisogno di script e stili: niente CSP lì.
                if (!context.Request.Path.StartsWithSegments("/swagger"))
                    headers.ContentSecurityPolicy = contentSecurityPolicy;

                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

                return Task.CompletedTask;
            });

            await next();
        });
    }
}
