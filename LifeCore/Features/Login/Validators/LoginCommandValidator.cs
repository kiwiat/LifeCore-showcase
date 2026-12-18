using FluentValidation;
using LifeCore.Features.Login.Handlers;

namespace LifeCore.Features.Login.Validators;

/// <summary>
/// Valida le credenziali ricevute per il login.
/// </summary>
public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(128);
    }
}