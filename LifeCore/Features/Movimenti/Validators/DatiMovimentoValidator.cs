using FluentValidation;
using LifeCore.Data;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Movimenti.Validators;

/// <summary>
/// Regole comuni a creazione e modifica di un movimento.
/// </summary>
public class DatiMovimentoValidator : AbstractValidator<IDatiMovimento>
{
    /// <summary>
    /// Inizializza le regole di validazione.
    /// </summary>
    /// <param name="db">Context usato per verificare la categoria.</param>
    public DatiMovimentoValidator(AppDbContext db)
    {
        RuleFor(x => x.Tipo)
            .IsInEnum()
            .WithMessage("Il tipo di movimento non è valido.");

        RuleFor(x => x.Data)
            .NotEqual(default(DateOnly))
            .WithMessage("La data è obbligatoria.");

        RuleFor(x => x.Importo)
            .GreaterThan(0)
            .WithMessage("L'importo deve essere maggiore di zero.")
            .PrecisionScale(18, 2, false)
            .WithMessage("L'importo può avere al massimo 2 decimali.");

        RuleFor(x => x.Descrizione)
            .Must(d => !string.IsNullOrWhiteSpace(d))
            .WithMessage("La descrizione è obbligatoria.")
            .MaximumLength(200)
            .WithMessage("La descrizione non può superare 200 caratteri.");

        RuleFor(x => x.Note)
            .MaximumLength(500)
            .WithMessage("Le note non possono superare 500 caratteri.");

        RuleFor(x => x.CategoriaId)
            .MustAsync(async (cmd, categoriaId, ct) =>
                await db.Categorie.AnyAsync(
                    c => c.Id == categoriaId && c.Tipo == cmd.Tipo,
                    ct))
            .WithMessage("La categoria non esiste o non è adatta a questo tipo di movimento.");

        RegoleConti.Applica(this, db);
    }
}

/// <summary>
/// Regole sui conti, comuni a movimenti e ricorrenze:
/// il conto deve esistere, e solo un trasferimento ha un conto di arrivo, diverso da quello di partenza.
/// </summary>
internal static class RegoleConti
{
    public static void Applica<T>(AbstractValidator<T> validator, AppDbContext db)
        where T : IDatiConti
    {
        validator.RuleFor(x => x.ContoId)
            .MustAsync(async (id, ct) => await db.Conti.AnyAsync(c => c.Id == id, ct))
            .WithMessage("Il conto non esiste.");

        validator.RuleFor(x => x.ContoDestinazioneId)
            .NotNull()
            .WithMessage("Indica il conto di arrivo del trasferimento.")
            .NotEqual(x => x.ContoId)
            .WithMessage("Il conto di arrivo deve essere diverso da quello di partenza.")
            .MustAsync(async (id, ct) => await db.Conti.AnyAsync(c => c.Id == id, ct))
            .WithMessage("Il conto di arrivo non esiste.")
            .When(x => x.Tipo == TipoMovimento.Trasferimento);
    }
}

/// <summary>
/// Valida la creazione di un movimento.
/// </summary>
public class CreaMovimentoValidator : AbstractValidator<CreaMovimentoCommand>
{
    public CreaMovimentoValidator(AppDbContext db)
    {
        Include(new DatiMovimentoValidator(db));
    }
}

/// <summary>
/// Valida la modifica di un movimento.
/// </summary>
public class ModificaMovimentoValidator : AbstractValidator<ModificaMovimentoCommand>
{
    public ModificaMovimentoValidator(AppDbContext db)
    {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("L'id non è valido.");

        Include(new DatiMovimentoValidator(db));
    }
}

/// <summary>
/// Valida il saldo iniziale del conto.
/// </summary>
public class ImpostaSaldoInizialeValidator : AbstractValidator<ImpostaSaldoInizialeCommand>
{
    public ImpostaSaldoInizialeValidator(AppDbContext db)
    {
        RuleFor(x => x.SaldoIniziale)
            .PrecisionScale(18, 2, false)
            .WithMessage("Il saldo può avere al massimo 2 decimali.");

        RuleFor(x => x.ContoId)
            .MustAsync(async (id, ct) => id == Domain.Entities.Conto.IdPrincipale || await db.Conti.AnyAsync(c => c.Id == id, ct))
            .WithMessage("Il conto non esiste.");
    }
}
