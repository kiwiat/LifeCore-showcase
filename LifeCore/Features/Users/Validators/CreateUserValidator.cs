using FluentValidation;
using LifeCore.Features.Users.Commands;
using LifeCore.Features.Users.Queries;

namespace LifeCore.Features.Users.Validators;

/// <summary>
/// Valida i dati per la creazione di un utente.
/// </summary>
public class CreateUserValidator
    : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .WithMessage("L'email è obbligatoria.")
            .EmailAddress()
            .WithMessage("L'email non ha un formato valido.");

        RuleFor(command => command.Password)
            .NotEmpty()
            .WithMessage("La password è obbligatoria.")
            .MinimumLength(8)
            .WithMessage("La password deve contenere almeno 8 caratteri.")
            .Matches("[A-Z]")
            .WithMessage("La password deve contenere almeno una maiuscola.")
            .Matches("[a-z]")
            .WithMessage("La password deve contenere almeno una minuscola.")
            .Matches("[0-9]")
            .WithMessage("La password deve contenere almeno una cifra.");
    }
}