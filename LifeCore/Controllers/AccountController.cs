using System.Security.Claims;
using LifeCore.Features.Users.DTOs;
using LifeCore.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LifeCore.Controllers;

/// <summary>
/// Espone le operazioni personali dell'utente autenticato.
/// </summary>
[ApiController]
[Route("api/account")]
[Authorize]
public class AccountController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Cambia la password dell'utente autenticato.
    /// </summary>
    [HttpPut("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var changed = await sender.Send(
                new ChangePasswordCommand(
                    userId,
                    request.CurrentPassword,
                    request.NewPassword),
                ct);

            if (!changed)
            {
                return Unauthorized();
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Cambio password non riuscito",
                Detail = ex.Message
            });
        }
    }
}