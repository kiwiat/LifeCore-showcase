using LifeCore.Data;
using LifeCore.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LifeCoreTests.Support;

/// <summary>
/// Identity vero (UserManager e RoleManager) su un database in memoria,
/// con i ruoli Admin e Ospite già creati.
/// </summary>
internal sealed class IdentityTestHost : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly AsyncServiceScope scope;

    private IdentityTestHost(ServiceProvider provider)
    {
        this.provider = provider;
        scope = provider.CreateAsyncScope();
    }

    public AppDbContext Db => scope.ServiceProvider.GetRequiredService<AppDbContext>();

    public UserManager<ApplicationUser> UserManager =>
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    public RoleManager<IdentityRole> RoleManager =>
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    /// <summary>
    /// Crea l'host con Identity su un database in memoria.
    /// </summary>
    /// <param name="conRuoli">Crea subito i ruoli Admin e Ospite.</param>
    public static async Task<IdentityTestHost> CreaAsync(bool conRuoli = true)
    {
        var databaseName = Guid.NewGuid().ToString();

        ServiceCollection services = new();

        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        IdentityTestHost host = new(services.BuildServiceProvider());

        if (conRuoli)
        {
            await host.RoleManager.CreateAsync(new IdentityRole("Admin"));
            await host.RoleManager.CreateAsync(new IdentityRole("Ospite"));
        }

        return host;
    }

    /// <summary>
    /// Crea un utente con la password e i ruoli indicati.
    /// </summary>
    public async Task<ApplicationUser> CreaUtenteAsync(
        string email,
        string password = Password,
        bool emailConfermata = false,
        params string[] ruoli)
    {
        ApplicationUser user = new()
        {
            UserName = email,
            Email = email,
            EmailConfirmed = emailConfermata
        };

        var result = await UserManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));

        foreach (var ruolo in ruoli)
            await UserManager.AddToRoleAsync(user, ruolo);

        return user;
    }

    /// <summary>
    /// Password valida per le regole predefinite di Identity (solo per i test).
    /// </summary>
    public const string Password = "Password1!";

    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }
}
