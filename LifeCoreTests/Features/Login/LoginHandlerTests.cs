using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LifeCore.Features.Login.DTOs;
using LifeCore.Features.Login.Handlers;
using LifeCore.Features.Login.Validators;
using LifeCoreTests.Support;
using Microsoft.Extensions.Configuration;

namespace LifeCoreTests.Features.Login;

public class LoginHandlerTests
{
    /// <summary>
    /// Configurazione JWT usata solo nei test (chiave di almeno 32 byte per HS256).
    /// </summary>
    private static IConfiguration ConfigurazioneJwt(string? chiaveMancante = null)
    {
        var valori = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "chiave-di-test-lunga-almeno-32-caratteri!!",
            ["Jwt:Issuer"] = "lifecore-test",
            ["Jwt:Audience"] = "lifecore-test-ui"
        };

        if (chiaveMancante is not null)
            valori.Remove(chiaveMancante);

        return new ConfigurationBuilder().AddInMemoryCollection(valori).Build();
    }

    /// <summary>
    /// Verifica che con credenziali corrette venga emesso un token valido 15 minuti,
    /// con issuer, audience, email e ruoli dell'utente.
    /// </summary>
    [Fact]
    public async Task Handle_CredenzialiCorrette_RestituisceTokenConRuoli()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var user = await host.CreaUtenteAsync("admin@test.local", ruoli: ["Admin", "Ospite"]);

        LoginHandler handler = new(host.UserManager, ConfigurazioneJwt());

        var prima = DateTimeOffset.UtcNow;

        LoginResponseDto risposta = await handler.Handle(
            new LoginCommand("admin@test.local", IdentityTestHost.Password),
            CancellationToken.None);

        Assert.Equal("Bearer", risposta.TokenType);
        Assert.InRange(risposta.ExpiresAt, prima.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(15));

        JwtSecurityToken token = new JwtSecurityTokenHandler().ReadJwtToken(risposta.AccessToken);

        Assert.Equal("lifecore-test", token.Issuer);
        Assert.Equal(["lifecore-test-ui"], token.Audiences);
        Assert.Equal(user.Id, token.Subject);
        Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "admin@test.local");
        Assert.Equal(
            ["Admin", "Ospite"],
            token.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).Order());
    }

    /// <summary>
    /// Verifica che password sbagliata ed email inesistente diano lo stesso errore,
    /// senza rivelare quale delle due è sbagliata.
    /// </summary>
    [Theory]
    [InlineData("admin@test.local", "PasswordSbagliata1!")]
    [InlineData("nessuno@test.local", IdentityTestHost.Password)]
    public async Task Handle_CredenzialiErrate_LanciaUnauthorized(string email, string password)
    {
        await using var host = await IdentityTestHost.CreaAsync();
        await host.CreaUtenteAsync("admin@test.local");

        LoginHandler handler = new(host.UserManager, ConfigurazioneJwt());

        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new LoginCommand(email, password), CancellationToken.None));

        Assert.Equal("Email o password non valide.", ex.Message);
    }

    /// <summary>
    /// Verifica che dopo 5 password sbagliate l'account resti bloccato anche con la
    /// password giusta, sempre con lo stesso messaggio generico (audit S-05).
    /// </summary>
    [Fact]
    public async Task Handle_CinqueTentativiFalliti_BloccaLAccount()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var user = await host.CreaUtenteAsync("admin@test.local");

        LoginHandler handler = new(host.UserManager, ConfigurazioneJwt());

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => handler.Handle(new LoginCommand("admin@test.local", "PasswordSbagliata1!"), CancellationToken.None));
        }

        Assert.True(await host.UserManager.IsLockedOutAsync(user));

        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new LoginCommand("admin@test.local", IdentityTestHost.Password), CancellationToken.None));

        Assert.Equal("Email o password non valide.", ex.Message);
    }

    /// <summary>
    /// Verifica che un login riuscito azzeri il conteggio dei tentativi falliti.
    /// </summary>
    [Fact]
    public async Task Handle_LoginRiuscito_AzzeraITentativiFalliti()
    {
        await using var host = await IdentityTestHost.CreaAsync();
        var user = await host.CreaUtenteAsync("admin@test.local");

        LoginHandler handler = new(host.UserManager, ConfigurazioneJwt());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new LoginCommand("admin@test.local", "PasswordSbagliata1!"), CancellationToken.None));

        Assert.Equal(1, await host.UserManager.GetAccessFailedCountAsync(user));

        await handler.Handle(new LoginCommand("admin@test.local", IdentityTestHost.Password), CancellationToken.None);

        Assert.Equal(0, await host.UserManager.GetAccessFailedCountAsync(user));
    }

    /// <summary>
    /// Verifica che una configurazione JWT incompleta venga segnalata chiaramente.
    /// </summary>
    [Theory]
    [InlineData("Jwt:Key")]
    [InlineData("Jwt:Issuer")]
    [InlineData("Jwt:Audience")]
    public async Task Handle_ConfigurazioneMancante_LanciaInvalidOperation(string chiave)
    {
        await using var host = await IdentityTestHost.CreaAsync();
        await host.CreaUtenteAsync("admin@test.local");

        LoginHandler handler = new(host.UserManager, ConfigurazioneJwt(chiave));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new LoginCommand("admin@test.local", IdentityTestHost.Password), CancellationToken.None));

        Assert.Contains(chiave, ex.Message);
    }

    /// <summary>
    /// Verifica le regole del validator del login.
    /// </summary>
    [Theory]
    [InlineData("admin@test.local", "x", true)]
    [InlineData("", "x", false)]
    [InlineData("non-una-email", "x", false)]
    [InlineData("admin@test.local", "", false)]
    public void Validator_ControllaEmailEPassword(string email, string password, bool valido)
    {
        var result = new LoginCommandValidator().Validate(new LoginCommand(email, password));

        Assert.Equal(valido, result.IsValid);
    }

    /// <summary>
    /// Verifica i limiti di lunghezza di email e password.
    /// </summary>
    [Fact]
    public void Validator_ValoriTroppoLunghi_RestituisceErrori()
    {
        var result = new LoginCommandValidator().Validate(
            new LoginCommand(new string('a', 250) + "@test.local", new string('x', 129)));

        Assert.Equal(2, result.Errors.Count);
    }
}
