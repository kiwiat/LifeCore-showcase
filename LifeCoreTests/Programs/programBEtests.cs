using FluentValidation;
using LifeCore.Data;
using LifeCore.Features.FattureLuce.Commands;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LifeCoreTests.Programs;

[Collection(ApplicazioneAvviataCollection.Nome)]
public class programBEtests
{
    [Fact]
    public void Program_RegistraIServiziPrincipali()
    {
        // Senza i job in background né le migrations automatiche: avviando l'API sul database di sviluppo
        // farebbero lavoro vero (ricorrenze, backup su Drive, modifiche allo schema) a ogni esecuzione dei test.
        using var radice = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factory = radice
            .WithWebHostBuilder(builder => builder
                .UseSetting(MigrazioniAllAvvio.Impostazione, "false")
                .ConfigureServices(services => services.RemoveAll<IHostedService>()));

        using IServiceScope scope = factory.Services.CreateScope();

        IServiceProvider services = scope.ServiceProvider;

        Assert.NotNull(
            services.GetService<AppDbContext>());

        Assert.NotNull(
            services.GetService<IValidator<CreaFatturaCommand>>());

        Assert.NotNull(
            services.GetService<TimeProvider>());

        Assert.Same(
            TimeProvider.System,
            services.GetRequiredService<TimeProvider>());
    }
}