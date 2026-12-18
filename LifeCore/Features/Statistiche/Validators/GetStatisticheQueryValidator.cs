using FluentValidation;
using LifeCore.Features.Statistiche.Queries;

namespace LifeCore.Features.Statistiche.Validators;

/// <summary>
/// Valida il mese richiesto.
/// </summary>
public class GetStatisticheQueryValidator : AbstractValidator<GetStatisticheQuery>
{
    public GetStatisticheQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Anno.HasValue == x.Mese.HasValue)
            .WithName("Periodo")
            .WithMessage("Indica sia l'anno sia il mese, oppure nessuno dei due.");

        RuleFor(x => x.Mese)
            .InclusiveBetween(1, 12)
            .WithMessage("Il mese deve essere tra 1 e 12.");

        RuleFor(x => x.Anno)
            .InclusiveBetween(2000, 2100)
            .WithMessage("L'anno deve essere tra 2000 e 2100.");
    }
}
