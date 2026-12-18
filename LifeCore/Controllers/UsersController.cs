
using LifeCore.Features.Login.Handlers;
using LifeCore.Features.Users.Commands;
using LifeCore.Features.Users.DTOs;
using LifeCore.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Espone gli endpoint per la gestione degli utenti.
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Recupera gli utenti applicando filtri e ordinamento.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<UserDto>>> GetAll(
        [FromQuery] GetUsersQuery query,
        CancellationToken ct)
    {
        var users = await sender.Send(query, ct);

        return Ok(users);
    }
    /// <summary>
    /// Elimina un utente identificato dalla sua email.
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(
        [FromQuery] string email,
        CancellationToken ct)
    {
        var deleted = await sender.Send(
            new DeleteUserCommand(email),
            ct);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Utente non trovato"
            });
        }

        return NoContent();
    }
    /// <summary>
    /// Crea un nuovo utente con ruolo Ospite.
    /// </summary>
    /// <param name="request">Dati del nuovo utente.</param>
    /// <param name="ct">Token di cancellazione.</param>
    /// <returns>Identificativo dell'utente creato.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<object>> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken ct)
    {
        try
        {
            var userId = await sender.Send(
                new CreateUserCommand(request.Email, request.Password),
                ct);

            return StatusCode(
                StatusCodes.Status201Created,
                new { Id = userId });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Creazione utente non riuscita",
                Detail = ex.Message
            });
        }
    }
}