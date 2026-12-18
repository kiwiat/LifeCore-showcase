using FluentValidation;
using LifeCore.Features.Movimenti.Queries;

namespace LifeCore.Features.Movimenti.Validators;

/// <summary>
/// Valida paginazione e intervallo di date della ricerca dei movimenti.
/// </summary>
public class GetMovimentiQueryValidator : AbstractValidator<GetMovimentiQuery>
{
    public GetMovimentiQueryValidator()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1)
            .WithMessage("La pagina deve essere almeno 1.");

        RuleFor(x => x.DimensionePagina)
            .InclusiveBetween(1, 100)
            .WithMessage("La dimensione della pagina deve essere tra 1 e 100.");

        RuleFor(x => x.Al)
            .GreaterThanOrEqualTo(x => x.Dal)
            .When(x => x.Dal.HasValue && x.Al.HasValue)
            .WithMessage("La data finale non può precedere quella iniziale.");
    }
}
