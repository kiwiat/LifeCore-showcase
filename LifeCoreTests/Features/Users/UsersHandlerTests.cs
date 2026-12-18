using LifeCore.Domain.Entities;
using LifeCore.Features.Users.Commands;
using LifeCore.Features.Users.Queries;
using LifeCore.Features.Users.Validators;
using LifeCoreTests.Support;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace LifeCoreTests.Features.Users;

public class UsersHandlerTests
{
    #region CreateUser

    /// <summary>
    /// Verifica che il nuovo utente venga creato con il ruolo Ospite e l'email non confermata.
    /// </summary>
    [Fact]
    public async Task CreateUser_CreaUtenteOspite()
    {
        await using var host = await IdentityTestHost.CreaAsync();

        string id = await new CreateUserHandler(host.UserManager).Handle(
            new CreateUserCommand("ospite@test.local", IdentityTestHost.Password),
            CancellationToken.None);

        var user = await host.UserManager.FindByIdAsync(id);

        Assert.NotNull(user);
        Assert.Equal("ospite@test.local", user.UserName);
        Assert.False(user.EmailConfirmed);
        Assert.Equal(["Ospite"], await host.UserManager.GetRolesAsync(user));
    }

    /// <summary>
    /// Verifica che non si possano creare due utenti con la stessa email.
    /// </summary>
    [Fact]
    public async Task CreateUser_EmailGiaUsata_LanciaErrore()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        await host.CreaUtenteAsync("ospite@test.local");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new CreateUserHandler(host.UserManager).Handle(
                new CreateUserCommand("ospite@test.local", IdentityTestHost.Password),
                CancellationToken.None));

        Assert.Equal("Esiste già un utente con questa email.", ex.Message);
    }

    /// <summary>
    /// Verifica che una password rifiutata da Identity venga riportata nell'errore.
    /// </summary>
    [Fact]
    public async Task CreateUser_PasswordRifiutata_LanciaErrore()
    {
        await using var host = await IdentityTestHost.CreaAsync();

        // Identity richiede anche un carattere speciale: il validator no.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new CreateUserHandler(host.UserManager).Handle(
                new CreateUserCommand("ospite@test.local", "Password1"),
                CancellationToken.None));

        Assert.StartsWith("Impossibile creare l'utente:", ex.Message);
        Assert.Null(await host.UserManager.FindByEmailAsync("ospite@test.local"));
    }

    /// <summary>
    /// Verifica che se il ruolo non può essere assegnato l'utente appena creato
    /// venga eliminato, per non lasciarlo senza ruolo.
    /// </summary>
    [Fact]
    public async Task CreateUser_RuoloNonAssegnato_EliminaUtente()
    {
        var userManager = MockUserManager();

        userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Ospite"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "ruolo non disponibile" }));
        userManager.Setup(m => m.DeleteAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new CreateUserHandler(userManager.Object).Handle(
                new CreateUserCommand("ospite@test.local", IdentityTestHost.Password),
                CancellationToken.None));

        Assert.Equal("Impossibile assegnare il ruolo Ospite: ruolo non disponibile", ex.Message);
        userManager.Verify(m => m.DeleteAsync(It.Is<ApplicationUser>(u => u.Email == "ospite@test.local")), Times.Once);
    }

    #endregion

    #region DeleteUser

    /// <summary>
    /// Verifica l'eliminazione di un utente esistente e il caso di utente inesistente.
    /// </summary>
    [Fact]
    public async Task DeleteUser_EliminaSoloSeEsiste()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        await host.CreaUtenteAsync("ospite@test.local");

        DeleteUserHandler handler = new(host.UserManager);

        Assert.True(await handler.Handle(new DeleteUserCommand("ospite@test.local"), CancellationToken.None));
        Assert.False(await handler.Handle(new DeleteUserCommand("ospite@test.local"), CancellationToken.None));
        Assert.Null(await host.UserManager.FindByEmailAsync("ospite@test.local"));
    }

    /// <summary>
    /// Verifica che un errore di Identity durante l'eliminazione venga riportato.
    /// </summary>
    [Fact]
    public async Task DeleteUser_EliminazioneFallita_LanciaErrore()
    {
        var userManager = MockUserManager();

        userManager.Setup(m => m.FindByEmailAsync("ospite@test.local")).ReturnsAsync(new ApplicationUser());
        userManager.Setup(m => m.DeleteAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "bloccato" }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new DeleteUserHandler(userManager.Object).Handle(
                new DeleteUserCommand("ospite@test.local"),
                CancellationToken.None));

        Assert.Equal("Impossibile eliminare l'utente: bloccato", ex.Message);
    }

    #endregion

    #region ChangePassword

    /// <summary>
    /// Verifica che dopo il cambio valga solo la nuova password.
    /// </summary>
    [Fact]
    public async Task ChangePassword_PasswordCorretta_CambiaPassword()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var user = await host.CreaUtenteAsync("admin@test.local");

        bool cambiata = await new ChangePasswordHandler(host.UserManager).Handle(
            new ChangePasswordCommand(user.Id, IdentityTestHost.Password, "NuovaPassword2!"),
            CancellationToken.None);

        Assert.True(cambiata);
        Assert.True(await host.UserManager.CheckPasswordAsync(user, "NuovaPassword2!"));
        Assert.False(await host.UserManager.CheckPasswordAsync(user, IdentityTestHost.Password));
    }

    /// <summary>
    /// Verifica che con la password attuale sbagliata il cambio venga rifiutato.
    /// </summary>
    [Fact]
    public async Task ChangePassword_PasswordAttualeSbagliata_LanciaErrore()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var user = await host.CreaUtenteAsync("admin@test.local");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new ChangePasswordHandler(host.UserManager).Handle(
                new ChangePasswordCommand(user.Id, "Sbagliata1!", "NuovaPassword2!"),
                CancellationToken.None));

        Assert.True(await host.UserManager.CheckPasswordAsync(user, IdentityTestHost.Password));
    }

    /// <summary>
    /// Verifica che per un utente inesistente il cambio restituisca false.
    /// </summary>
    [Fact]
    public async Task ChangePassword_UtenteInesistente_RestituisceFalse()
    {
        await using var host = await IdentityTestHost.CreaAsync();

        Assert.False(await new ChangePasswordHandler(host.UserManager).Handle(
            new ChangePasswordCommand("id-inesistente", IdentityTestHost.Password, "NuovaPassword2!"),
            CancellationToken.None));
    }

    #endregion

    #region GetUsers

    private static async Task<IdentityTestHost> HostConUtentiAsync()
    {
        var host = await IdentityTestHost.CreaAsync();

        await host.CreaUtenteAsync("bianca@test.local", emailConfermata: true, ruoli: ["Admin"]);
        await host.CreaUtenteAsync("anna@test.local", ruoli: ["Ospite"]);
        await host.CreaUtenteAsync("carlo@altro.local", emailConfermata: true, ruoli: ["Ospite"]);

        return host;
    }

    private static async Task<List<string?>> EmailAsync(IdentityTestHost host, GetUsersQuery query) =>
        (await new GetUsersHandler(host.Db, host.UserManager).Handle(query, CancellationToken.None))
        .Select(u => u.Email)
        .ToList();

    /// <summary>
    /// Verifica l'ordinamento per email e per username, in entrambe le direzioni.
    /// </summary>
    [Theory]
    [InlineData(OrdinaUtentiPer.Email, DirezioneOrdinamento.Asc, "anna@test.local")]
    [InlineData(OrdinaUtentiPer.Email, DirezioneOrdinamento.Desc, "carlo@altro.local")]
    [InlineData(OrdinaUtentiPer.UserName, DirezioneOrdinamento.Asc, "anna@test.local")]
    [InlineData(OrdinaUtentiPer.UserName, DirezioneOrdinamento.Desc, "carlo@altro.local")]
    [InlineData((OrdinaUtentiPer)99, DirezioneOrdinamento.Asc, "anna@test.local")]
    public async Task GetUsers_Ordinamento(OrdinaUtentiPer ordinaPer, DirezioneOrdinamento direzione, string primo)
    {
        await using var host = await HostConUtentiAsync();

        var email = await EmailAsync(host, new GetUsersQuery(OrdinaPer: ordinaPer, Direzione: direzione));

        Assert.Equal(3, email.Count);
        Assert.Equal(primo, email[0]);
    }

    /// <summary>
    /// Verifica i filtri per testo, email confermata e ruolo, e che i ruoli vengano restituiti.
    /// </summary>
    [Fact]
    public async Task GetUsers_ApplicaFiltri()
    {
        await using var host = await HostConUtentiAsync();

        Assert.Equal(["anna@test.local", "bianca@test.local"], await EmailAsync(host, new GetUsersQuery(Ricerca: " test.local ")));
        Assert.Equal(["anna@test.local"], await EmailAsync(host, new GetUsersQuery(EmailConfermata: false)));
        Assert.Equal(["anna@test.local", "carlo@altro.local"], await EmailAsync(host, new GetUsersQuery(Ruolo: "Ospite")));

        var admin = Assert.Single(await new GetUsersHandler(host.Db, host.UserManager).Handle(
            new GetUsersQuery(Ruolo: "Admin"),
            CancellationToken.None));

        Assert.Equal(["Admin"], admin.Roles);
        Assert.True(admin.EmailConfirmed);
    }

    #endregion

    #region Validator

    /// <summary>
    /// Verifica le regole su email e robustezza della password.
    /// </summary>
    [Theory]
    [InlineData("ospite@test.local", "Password1", null)]
    [InlineData("", "Password1", "L'email è obbligatoria.")]
    [InlineData("non-email", "Password1", "L'email non ha un formato valido.")]
    [InlineData("ospite@test.local", "", "La password è obbligatoria.")]
    [InlineData("ospite@test.local", "Pass1", "La password deve contenere almeno 8 caratteri.")]
    [InlineData("ospite@test.local", "password1", "La password deve contenere almeno una maiuscola.")]
    [InlineData("ospite@test.local", "PASSWORD1", "La password deve contenere almeno una minuscola.")]
    [InlineData("ospite@test.local", "Passwordd", "La password deve contenere almeno una cifra.")]
    public void CreateUserValidator_ControllaEmailEPassword(string email, string password, string? errore)
    {
        var result = new CreateUserValidator().Validate(new CreateUserCommand(email, password));

        if (errore is null)
            Assert.True(result.IsValid);
        else
            Assert.Contains(result.Errors, e => e.ErrorMessage == errore);
    }

    #endregion

    private static Mock<UserManager<ApplicationUser>> MockUserManager() =>
        new(Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
}
