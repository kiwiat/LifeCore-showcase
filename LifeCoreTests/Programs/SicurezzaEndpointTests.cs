using LifeCore.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LifeCoreTests.Programs;

/// <summary>
/// Controlli di sicurezza sull'API avviata davvero: endpoint anonimi, fallback policy,
/// intestazioni (audit Q-02, S-08, S-12).
/// </summary>
[Collection(ApplicazioneAvviataCollection.Nome)]
public class SicurezzaEndpointTests
{
    /// <summary>
    /// Gli unici endpoint raggiungibili senza login. Aggiungerne uno è una scelta da
    /// motivare nel modello delle minacce, non un effetto collaterale.
    /// </summary>
    private static readonly string[] EndpointAnonimiAttesi =
    [
        "api/auth/login",
        "openapi/{documentName}.json"
    ];

    private static ApiDiTest CreaApi() => new();

    /// <summary>
    /// API in Development senza migrations né job in background. Una sottoclasse invece di
    /// WithWebHostBuilder, che lascerebbe da chiudere la factory di partenza.
    /// </summary>
    private sealed class ApiDiTest : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
            .UseEnvironment("Development")
            .UseSetting(MigrazioniAllAvvio.Impostazione, "false")
            .ConfigureServices(services => services.RemoveAll<IHostedService>());
    }

    /// <summary>
    /// Verifica che solo gli endpoint previsti siano anonimi.
    /// </summary>
    [Fact]
    public void Endpoint_SoloQuelliPrevistiSonoAnonimi()
    {
        using var factory = CreaApi();

        var anonimi = factory.Services
            .GetRequiredService<EndpointDataSource>()
            .Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText!.TrimStart('/'))
            .Order()
            .ToArray();

        Assert.Equal(EndpointAnonimiAttesi.Order(), anonimi);
    }

    /// <summary>
    /// Verifica che /health, senza attributi propri, chieda il login per la fallback policy
    /// e che le risposte portino le intestazioni di sicurezza.
    /// </summary>
    [Fact]
    public async Task Health_SenzaToken_401ConIntestazioniDiSicurezza()
    {
        using var factory = CreaApi();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(StatusCodes.Status401Unauthorized, (int)response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
