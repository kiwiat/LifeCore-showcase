using FluentValidation;
using LifeCore.Features.Candidature.Commands;

namespace LifeCore.Features.Candidature.Validators;

/// <summary>
/// Valida la modifica di una candidatura (regole comuni in <see cref="DatiCandidaturaValidator{T}"/>).
/// </summary>
public class UpdateCandidaturaValidator
    : DatiCandidaturaValidator<UpdateCandidaturaCommand>
{
    public UpdateCandidaturaValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0);
    }
}
