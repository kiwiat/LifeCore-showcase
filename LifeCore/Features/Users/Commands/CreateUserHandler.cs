using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace LifeCore.Features.Users.Commands;

/// <summary>
/// Richiede la creazione di un nuovo utente.
/// </summary>
/// <param name="Email">Email del nuovo utente.</param>
/// <param name="Password">Password iniziale del nuovo utente.</param>
public record CreateUserCommand(
    string Email,
    string Password) : IRequest<string>;

/// <summary>
/// Gestisce la creazione di un nuovo utente.
/// </summary>
public class CreateUserHandler(
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<CreateUserCommand, string>
{
    /// <summary>
    /// Crea un utente e gli assegna il ruolo Ospite.
    /// </summary>
    /// <param name="request">Dati del nuovo utente.</param>
    /// <param name="ct">Token di cancellazione.</param>
    /// <returns>Identificativo dell'utente creato.</returns>
    public async Task<string> Handle(
        CreateUserCommand request,
        CancellationToken ct)
    {
        var existingUser = await userManager.FindByEmailAsync(
            request.Email);

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                "Esiste già un utente con questa email.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = false
        };

        var createResult = await userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                createResult.Errors.Select(
                    error => error.Description));

            throw new InvalidOperationException(
                $"Impossibile creare l'utente: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(
            user,
            "Ospite");

        if (!roleResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                roleResult.Errors.Select(
                    error => error.Description));

            // Evita di lasciare un utente creato senza il ruolo previsto.
            await userManager.DeleteAsync(user);

            throw new InvalidOperationException(
                $"Impossibile assegnare il ruolo Ospite: {errors}");
        }

        return user.Id;
    }
}