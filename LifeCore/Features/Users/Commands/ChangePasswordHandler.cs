using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace LifeCore.Features.Users.Queries;

/// <summary>
/// Richiede il cambio della password dell'utente autenticato.
/// </summary>
/// <param name="UserId">Identificativo dell'utente autenticato.</param>
/// <param name="CurrentPassword">Password attuale.</param>
/// <param name="NewPassword">Nuova password.</param>
public record ChangePasswordCommand(
    string UserId,
    string CurrentPassword,
    string NewPassword) : IRequest<bool>;

/// <summary>
/// Gestisce il cambio della password dell'utente.
/// </summary>
public class ChangePasswordHandler(
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<ChangePasswordCommand, bool>
{
    public async Task<bool> Handle(
        ChangePasswordCommand request,
        CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(request.UserId);

        if (user is null)
        {
            return false;
        }

        var result = await userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(errors);
        }

        return true;
    }
}