using FluentValidation;
using LifeCore.Data;
using LifeCore.Features.Movimenti.Validators;
using LifeCore.Features.Ricorrenze.Commands;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Ricorrenze.Validators;

/// <summary>
/// Valida la creazione di una ricorrenza.
/// </summary>
public class CreaRicorrenzaValidator : AbstractValidator<CreaRicorrenzaCommand>
{
    public CreaRicorrenzaValidator(AppDbContext db)
    {
        RuleFor(x => x.Tipo)
            .IsInEnum()
            .WithMessage("Il tipo di movimento non è valido.");

        RuleFor(x => x.Frequenza)
            .IsInEnum()
            .WithMessage("La frequenza non è valida.");

        RuleFor(x => x.DataInizio)
            .NotEqual(default(DateOnly))
            .WithMessage("La data della prima scadenza è obbligatoria.");

        RuleFor(x => x.DataFine)
            .GreaterThanOrEqualTo(x => x.DataInizio)
            .When(x => x.DataFine.HasValue)
            .WithMessage("La data di fine non può precedere la prima scadenza.");

        RuleFor(x => x)
            .Must(x => !(x.NumeroOccorrenze.HasValue && x.DataFine.HasValue))
            .WithName("Fine")
            .WithMessage("Indica il numero di scadenze oppure la data di fine, non entrambi.");

        RuleFor(x => x.CategoriaId)
            .MustAsync(async (cmd, categoriaId, ct) =>
                await db.Categorie.AnyAsync(c => c.Id == categoriaId && c.Tipo == cmd.Tipo, ct))
            .WithMessage("La categoria non esiste o non è adatta a questo tipo di movimento.");

        RegoleComuni.Applica(this, x => x.Descrizione, x => x.Importo, x => x.Note, x => x.NumeroOccorrenze);
        RegoleConti.Applica(this, db);
    }
}

/// <summary>
/// Valida la modifica di una ricorrenza.
/// </summary>
public class ModificaRicorrenzaValidator : AbstractValidator<ModificaRicorrenzaCommand>
{
    public ModificaRicorrenzaValidator(AppDbContext db)
    {
        RuleFor(x => x)
            .Must(x => !(x.NumeroOccorrenze.HasValue && x.DataFine.HasValue))
            .WithName("Fine")
            .WithMessage("Indica il numero di scadenze oppure la data di fine, non entrambi.");

        // Il tipo non cambia: la categoria deve essere dello stesso tipo della ricorrenza.
        RuleFor(x => x.CategoriaId)
            .MustAsync(async (cmd, categoriaId, ct) =>
            {
                var tipo = await db.Ricorrenze
                    .Where(r => r.Id == cmd.Id)
                    .Select(r => (int?)r.Tipo)
                    .FirstOrDefaultAsync(ct);

                // Ricorrenza inesistente: risponde 404 l'handler.
                return tipo is null ||
                       await db.Categorie.AnyAsync(c => c.Id == categoriaId && (int)c.Tipo == tipo, ct);
            })
            .WithMessage("La categoria non esiste o non è adatta a questo tipo di movimento.");

        // Non si può scendere sotto le scadenze già elaborate.
        RuleFor(x => x.NumeroOccorrenze)
            .MustAsync(async (cmd, numero, ct) =>
                !await db.Ricorrenze.AnyAsync(r => r.Id == cmd.Id && r.OccorrenzeGenerate > numero, ct))
            .When(x => x.NumeroOccorrenze.HasValue)
            .WithMessage("Il numero di scadenze non può essere inferiore a quelle già registrate.");

        RegoleComuni.Applica(this, x => x.Descrizione, x => x.Importo, x => x.Note, x => x.NumeroOccorrenze);
    }
}

/// <summary>
/// Regole comuni a creazione e modifica.
/// </summary>
internal static class RegoleComuni
{
    public static void Applica<T>(
        AbstractValidator<T> validator,
        System.Linq.Expressions.Expression<Func<T, string>> descrizione,
        System.Linq.Expressions.Expression<Func<T, decimal>> importo,
        System.Linq.Expressions.Expression<Func<T, string?>> note,
        System.Linq.Expressions.Expression<Func<T, int?>> numeroOccorrenze)
    {
        // 180 e non 200: ai movimenti generati si aggiunge " (3/10)".
        validator.RuleFor(descrizione)
            .Must(d => !string.IsNullOrWhiteSpace(d))
            .WithMessage("La descrizione è obbligatoria.")
            .MaximumLength(180)
            .WithMessage("La descrizione non può superare 180 caratteri.");

        validator.RuleFor(importo)
            .GreaterThan(0)
            .WithMessage("L'importo deve essere maggiore di zero.")
            .PrecisionScale(18, 2, false)
            .WithMessage("L'importo può avere al massimo 2 decimali.");

        validator.RuleFor(note)
            .MaximumLength(500)
            .WithMessage("Le note non possono superare 500 caratteri.");

        validator.RuleFor(numeroOccorrenze)
            .InclusiveBetween(1, 1200)
            .WithMessage("Il numero di scadenze deve essere tra 1 e 1200.");
    }
}

/// <summary>
/// Valida la conferma di una proposta.
/// </summary>
public class ConfermaMovimentoValidator : AbstractValidator<ConfermaMovimentoCommand>
{
    public ConfermaMovimentoValidator()
    {
        RuleFor(x => x.Importo)
            .GreaterThan(0)
            .WithMessage("L'importo deve essere maggiore di zero.")
            .PrecisionScale(18, 2, false)
            .WithMessage("L'importo può avere al massimo 2 decimali.")
            .When(x => x.Importo.HasValue);

        RuleFor(x => x.Data)
            .NotEqual(default(DateOnly))
            .When(x => x.Data.HasValue)
            .WithMessage("La data non è valida.");
    }
}
