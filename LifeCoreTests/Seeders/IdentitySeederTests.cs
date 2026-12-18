using LifeCore.Seeders;
using LifeCoreTests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;

namespace LifeCoreTests.Seeders;

public class IdentitySeederTests
{
    private static IConfiguration Configurazione(string? email = "admin@test.local", string? password = IdentityTestHost.Password) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Identity:AdminEmail"] = email,
                ["Identity:AdminPassword"] = password
            })
            .Build();

    /// <summary>
    /// Verifica che su un database vuoto vengano creati i ruoli e l'Admin
    /// con email confermata, e che una seconda esecuzione non cambi nulla.
    /// </summary>
    [Fact]
    public async Task Seed_DatabaseVuoto_CreaRuoliEAdmin()
    {
        await using var host = await IdentityTestHost.CreaAsync(conRuoli: false);

        IdentitySeeder seeder = new(host.RoleManager, host.UserManager, Configurazione());

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        Assert.True(await host.RoleManager.RoleExistsAsync("Admin"));
        Assert.True(await host.RoleManager.RoleExistsAsync("Ospite"));

        var admin = await host.UserManager.FindByEmailAsync("admin@test.local");

        Assert.NotNull(admin);
        Assert.True(admin.EmailConfirmed);
        Assert.Equal(["Admin"], await host.UserManager.GetRolesAsync(admin));
        Assert.Single(host.UserManager.Users);
    }

    /// <summary>
    /// Verifica che a un utente già esistente senza ruolo venga dato il ruolo Admin.
    /// </summary>
    [Fact]
    public async Task Seed_AdminSenzaRuolo_AggiungeRuolo()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var esistente = await host.CreaUtenteAsync("admin@test.local");

        await new IdentitySeeder(host.RoleManager, host.UserManager, Configurazione()).SeedAsync();

        Assert.True(await host.UserManager.IsInRoleAsync(esistente, "Admin"));
    }

    /// <summary>
    /// Verifica che senza credenziali configurate il seeding si fermi con un errore chiaro.
    /// </summary>
    [Theory]
    [InlineData(null, IdentityTestHost.Password)]
    [InlineData("admin@test.local", "")]
    public async Task Seed_CredenzialiMancanti_LanciaErrore(string? email, string? password)
    {
        await using var host = await IdentityTestHost.CreaAsync();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new IdentitySeeder(host.RoleManager, host.UserManager, Configurazione(email, password)).SeedAsync());

        Assert.Equal("Le credenziali iniziali dell'Admin non sono configurate.", ex.Message);
    }

    /// <summary>
    /// Verifica che una password rifiutata da Identity venga riportata con codice e descrizione.
    /// </summary>
    [Fact]
    public async Task Seed_PasswordRifiutata_LanciaErroreConDettagli()
    {
        await using var host = await IdentityTestHost.CreaAsync();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new IdentitySeeder(host.RoleManager, host.UserManager, Configurazione(password: "corta")).SeedAsync());

        Assert.StartsWith("Errore durante il seeding di Identity:", ex.Message);
        Assert.Contains("PasswordTooShort", ex.Message);
    }

    /// <summary>
    /// Verifica che un errore nella creazione di un ruolo fermi il seeding.
    /// </summary>
    [Fact]
    public async Task Seed_RuoloNonCreato_LanciaErrore()
    {
        await using var host = await IdentityTestHost.CreaAsync(conRuoli: false);

        Mock<RoleManager<IdentityRole>> roleManager = new(
            Mock.Of<IRoleStore<IdentityRole>>(), null!, null!, null!, null!);

        roleManager.Setup(r => r.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        roleManager.Setup(r => r.CreateAsync(It.IsAny<IdentityRole>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "Errore", Description = "ruolo" }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new IdentitySeeder(roleManager.Object, host.UserManager, Configurazione()).SeedAsync());

        Assert.Contains("Errore: ruolo", ex.Message);
    }
}
