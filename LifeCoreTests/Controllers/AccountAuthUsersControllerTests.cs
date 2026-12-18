using System.Security.Claims;
using LifeCore.Controllers;
using LifeCore.Features.Login.DTOs;
using LifeCore.Features.Login.Handlers;
using LifeCore.Features.Users.Commands;
using LifeCore.Features.Users.DTOs;
using LifeCore.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace LifeCoreTests.Controllers;

/// <summary>
/// Test dei controller di autenticazione, account e utenti.
/// </summary>
public class AccountAuthUsersControllerTests
{
    private readonly Mock<ISender> sender = new();

    /// <summary>
    /// Imposta sul controller un utente autenticato con i claim indicati.
    /// </summary>
    private static T ConUtente<T>(T controller, params Claim[] claims) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
            }
        };

        return controller;
    }

    #region AuthController

    /// <summary>
    /// Verifica che /me restituisca id, email e ruoli presi dal token.
    /// </summary>
    [Fact]
    public void Me_RestituisceDatiDelToken()
    {
        var controller = ConUtente(
            new AuthController(sender.Object),
            new Claim(ClaimTypes.NameIdentifier, "u1"),
            new Claim(ClaimTypes.Email, "admin@test.local"),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(ClaimTypes.Role, "Ospite"));

        object body = Assert.IsType<OkObjectResult>(controller.Me().Result).Value!;

        Assert.Equal("u1", Proprieta(body, "UserId"));
        Assert.Equal("admin@test.local", Proprieta(body, "Email"));
        Assert.Equal(new[] { "Admin", "Ospite" }, Proprieta(body, "Roles"));
    }

    /// <summary>
    /// Legge una proprietà di un oggetto anonimo restituito dal controller.
    /// </summary>
    private static object? Proprieta(object oggetto, string nome) =>
        oggetto.GetType().GetProperty(nome)!.GetValue(oggetto);

    /// <summary>
    /// Verifica che il login riuscito restituisca il token.
    /// </summary>
    [Fact]
    public async Task Login_CredenzialiCorrette_RestituisceOk()
    {
        LoginResponseDto token = new("jwt", DateTimeOffset.UtcNow.AddMinutes(15));

        sender.Setup(s => s.Send(new LoginCommand("admin@test.local", "pwd"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var result = await new AuthController(sender.Object)
            .Login(new LoginRequestDto("admin@test.local", "pwd"), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(token, ok.Value);
    }

    /// <summary>
    /// Verifica che credenziali errate diano 401 con un messaggio generico.
    /// </summary>
    [Fact]
    public async Task Login_CredenzialiErrate_RestituisceUnauthorized()
    {
        sender.Setup(s => s.Send(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await new AuthController(sender.Object)
            .Login(new LoginRequestDto("admin@test.local", "sbagliata"), CancellationToken.None);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var problema = Assert.IsType<ProblemDetails>(unauthorized.Value);
        Assert.Equal("Email o password non valide.", problema.Detail);
    }

    #endregion

    #region AccountController

    private AccountController Account(bool conId = true) =>
        conId
            ? ConUtente(new AccountController(sender.Object), new Claim(ClaimTypes.NameIdentifier, "u1"))
            : ConUtente(new AccountController(sender.Object));

    private static readonly ChangePasswordRequestDto Richiesta = new("Vecchia1!", "Nuova1234!");

    /// <summary>
    /// Verifica che il cambio password riuscito restituisca 204,
    /// usando l'id dell'utente autenticato.
    /// </summary>
    [Fact]
    public async Task ChangePassword_Riuscito_RestituisceNoContent()
    {
        sender.Setup(s => s.Send(new ChangePasswordCommand("u1", "Vecchia1!", "Nuova1234!"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.IsType<NoContentResult>(await Account().ChangePassword(Richiesta, CancellationToken.None));
    }

    /// <summary>
    /// Verifica che senza id nel token o con utente non trovato si ottenga 401.
    /// </summary>
    [Fact]
    public async Task ChangePassword_UtenteNonValido_RestituisceUnauthorized()
    {
        sender.Setup(s => s.Send(It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Assert.IsType<UnauthorizedResult>(await Account(conId: false).ChangePassword(Richiesta, CancellationToken.None));
        Assert.IsType<UnauthorizedResult>(await Account().ChangePassword(Richiesta, CancellationToken.None));
    }

    /// <summary>
    /// Verifica che una password rifiutata da Identity dia 400 con il motivo.
    /// </summary>
    [Fact]
    public async Task ChangePassword_PasswordRifiutata_RestituisceBadRequest()
    {
        sender.Setup(s => s.Send(It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Password errata."));

        var bad = Assert.IsType<BadRequestObjectResult>(await Account().ChangePassword(Richiesta, CancellationToken.None));
        Assert.Equal("Password errata.", Assert.IsType<ProblemDetails>(bad.Value).Detail);
    }

    #endregion

    #region UsersController

    /// <summary>
    /// Verifica che l'elenco restituisca gli utenti ricevuti dall'handler.
    /// </summary>
    [Fact]
    public async Task Users_GetAll_RestituisceUtenti()
    {
        List<UserDto> utenti = [new("u1", "admin@test.local", "admin@test.local", true, ["Admin"])];

        sender.Setup(s => s.Send(It.IsAny<GetUsersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(utenti);

        var result = await new UsersController(sender.Object).GetAll(new GetUsersQuery(), CancellationToken.None);

        Assert.Same(utenti, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    /// <summary>
    /// Verifica i due esiti dell'eliminazione: 204 se esiste, 404 se no.
    /// </summary>
    [Theory]
    [InlineData(true, typeof(NoContentResult))]
    [InlineData(false, typeof(NotFoundObjectResult))]
    public async Task Users_Delete_RestituisceEsito(bool eliminato, Type atteso)
    {
        sender.Setup(s => s.Send(new DeleteUserCommand("ospite@test.local"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eliminato);

        var result = await new UsersController(sender.Object).Delete("ospite@test.local", CancellationToken.None);

        Assert.IsType(atteso, result);
    }

    /// <summary>
    /// Verifica che la creazione restituisca 201 con l'id, o 400 con il motivo.
    /// </summary>
    [Fact]
    public async Task Users_Create_RestituisceCreatedOBadRequest()
    {
        CreateUserRequestDto richiesta = new("ospite@test.local", "Password1!");
        UsersController controller = new(sender.Object);

        sender.Setup(s => s.Send(new CreateUserCommand("ospite@test.local", "Password1!"), It.IsAny<CancellationToken>()))
            .ReturnsAsync("u2");

        var creato = Assert.IsType<ObjectResult>((await controller.Create(richiesta, CancellationToken.None)).Result);
        Assert.Equal(StatusCodes.Status201Created, creato.StatusCode);

        sender.Setup(s => s.Send(It.IsAny<CreateUserCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Esiste già un utente con questa email."));

        var bad = Assert.IsType<BadRequestObjectResult>((await controller.Create(richiesta, CancellationToken.None)).Result);
        Assert.Equal("Esiste già un utente con questa email.", Assert.IsType<ProblemDetails>(bad.Value).Detail);
    }

    #endregion
}
