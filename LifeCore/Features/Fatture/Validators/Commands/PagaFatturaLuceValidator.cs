using FluentValidation;
using LifeCore.Features.FattureLuce.Commands;

namespace LifeCore.Features.FattureLuce.Validators.Commands;

public class PagaFatturaLuceValidator : AbstractValidator<PagaFatturaCommand>
{
    public PagaFatturaLuceValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("L'id non è valido.");
    }
}