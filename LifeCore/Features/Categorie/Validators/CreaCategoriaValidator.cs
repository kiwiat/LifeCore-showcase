using FluentValidation;
using LifeCore.Data;
using LifeCore.Features.Categorie.Commands;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Categorie.Validators;

/// <summary>
/// Valida la creazione di una categoria.
/// </summary>
public class CreaCategoriaValidator : AbstractValidator<CreaCategoriaCommand>
{
    public CreaCategoriaValidator(AppDbContext db)
    {
        RuleFor(x => x.Tipo)
            .IsInEnum()
            .WithMessage("Il tipo di movimento non è valido.");

        RuleFor(x => x.Nome)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n))
            .WithMessage("Il nome è obbligatorio.")
            .MaximumLength(100)
            .WithMessage("Il nome non può superare 100 caratteri.")
            .MustAsync(async (cmd, nome, ct) =>
                !await db.Categorie.AnyAsync(
                    c => c.Tipo == cmd.Tipo && c.Nome == nome.Trim(),
                    ct))
            .WithMessage("Esiste già una categoria con questo nome.");
    }
}
