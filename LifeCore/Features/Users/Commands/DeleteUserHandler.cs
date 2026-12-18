using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace LifeCore.Features.Users.Commands;

/// <summary>
/// Richiede l'eliminazione di un utente.
/// </summary>
/// <param name="Email">Email dell'utente da eliminare.</param>
public record DeleteUserCommand(string Email) : IRequest<bool>;

/// <summary>
/// Gestisce l'eliminazione di un utente.
/// </summary>
public class DeleteUserHandler(
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<DeleteUserCommand, bool>
{
    /// <inheritdoc />
    public async Task<bool> Handle(
        DeleteUserCommand request,
        CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            return false;
        }

        var result = await userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Impossibile eliminare l'utente: {errors}");
        }

        return true;
    }
}