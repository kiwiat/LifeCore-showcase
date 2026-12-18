using FluentValidation;
using LifeCore.Features.Candidature.Commands;

namespace LifeCore.Features.Candidature.Validators;

/// <summary>
/// Regole comuni a creazione e modifica di una candidatura.
/// </summary>
public abstract class DatiCandidaturaValidator<T> : AbstractValidator<T>
    where T : IDatiCandidatura
{
    protected DatiCandidaturaValidator()
    {
        RuleFor(x => x.Azienda)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Ruolo)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Portale)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Stato)
            .IsInEnum();

        // Solo indirizzi web assoluti: un link "javascript:" o "data:" salvato qui
        // verrebbe eseguito al clic nella UI (audit S-06).
        RuleFor(x => x.LinkOfferta)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(2000)
            .Must(LinkWeb.Valido)
            .WithMessage("Il link deve iniziare con http:// o https://.")
            .When(x => !string.IsNullOrWhiteSpace(x.LinkOfferta));

        RuleFor(x => x.Note)
            .MaximumLength(2000)
            .When(x => x.Note is not null);

        RuleFor(x => x.Tipo)
            .IsInEnum()
            .When(x => x.Tipo is not null);

        RuleFor(x => x.ClienteFinale)
            .MaximumLength(200)
            .When(x => x.ClienteFinale is not null);

        RuleFor(x => x.Agenzia)
            .MaximumLength(200)
            .When(x => x.Agenzia is not null);

        RuleFor(x => x.Referente)
            .MaximumLength(200)
            .When(x => x.Referente is not null);

        RuleFor(x => x.Sede)
            .MaximumLength(200)
            .When(x => x.Sede is not null);

        RuleFor(x => x.Modalita)
            .IsInEnum()
            .When(x => x.Modalita is not null);

        RuleFor(x => x.DistanzaKm)
            .InclusiveBetween(0, 2000)
            .When(x => x.DistanzaKm is not null)
            .WithMessage("La distanza va da 0 a 2000 km.");

        RuleFor(x => x.RalAnnuncioMin).SetValidator(new RalValidator()).When(x => x.RalAnnuncioMin is not null);
        RuleFor(x => x.RalAnnuncioMax).SetValidator(new RalValidator()).When(x => x.RalAnnuncioMax is not null);
        RuleFor(x => x.RalIndicata).SetValidator(new RalValidator()).When(x => x.RalIndicata is not null);
        RuleFor(x => x.RalProposta).SetValidator(new RalValidator()).When(x => x.RalProposta is not null);

        RuleFor(x => x)
            .Must(x => x.RalAnnuncioMin <= x.RalAnnuncioMax)
            .When(x => x.RalAnnuncioMin is not null && x.RalAnnuncioMax is not null)
            .WithName(nameof(IDatiCandidatura.RalAnnuncioMax))
            .WithMessage("Nel range dell'annuncio il minimo non può superare il massimo.");

        RuleFor(x => x.Condizioni)
            .MaximumLength(2000)
            .When(x => x.Condizioni is not null);

        RuleFor(x => x.TestoAnnuncio)
            .MaximumLength(20000)
            .When(x => x.TestoAnnuncio is not null);

        RuleFor(x => x.Priorita)
            .InclusiveBetween(1, 5)
            .When(x => x.Priorita is not null)
            .WithMessage("La priorità va da 1 a 5.");
    }
}

/// <summary>
/// Una RAL: positiva, al massimo due decimali.
/// </summary>
public class RalValidator : AbstractValidator<decimal?>
{
    public RalValidator()
    {
        RuleFor(x => x)
            .GreaterThan(0)
            .WithMessage("La RAL deve essere positiva.")
            .PrecisionScale(18, 2, false)
            .WithMessage("La RAL può avere al massimo due decimali.");
    }
}

/// <summary>
/// Controllo dei link verso siti esterni.
/// </summary>
public static class LinkWeb
{
    /// <summary>
    /// Vero se il testo è un indirizzo assoluto http o https.
    /// </summary>
    public static bool Valido(string? link) =>
        Uri.TryCreate(link?.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
