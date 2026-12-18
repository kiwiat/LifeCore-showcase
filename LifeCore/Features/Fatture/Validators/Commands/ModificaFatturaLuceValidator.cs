using FluentValidation;
using LifeCore.Data;
using LifeCore.Features.FattureLuce.Commands;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.FattureLuce.Validators.Commands;

/// <summary>
/// Valida i dati necessari per la modifica di una fattura della luce.
/// </summary>
public class ModificaFatturaLuceValidator
    : AbstractValidator<ModificaFatturaCommand>
{
    /// <summary>
    /// Inizializza le regole di validazione per la modifica di una fattura.
    /// </summary>
    /// <param name="db">
    /// Context utilizzato per verificare l'unicità del mese di riferimento.
    /// </param>
    public ModificaFatturaLuceValidator(AppDbContext db)
    {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("L'id non è valido.");

        RuleFor(x => x.Importo)
            .GreaterThan(0)
            .WithMessage("L'importo deve essere maggiore di zero.")
            .PrecisionScale(18, 2, false)
            .WithMessage("L'importo può avere al massimo 2 decimali.");

        RuleFor(x => x.DataEmissione)
            .NotEqual(default(DateOnly))
            .WithMessage("La data di emissione è obbligatoria.");

        RuleFor(x => x.DataScadenza)
            .NotEqual(default(DateOnly))
            .WithMessage("La data di scadenza è obbligatoria.")
            .GreaterThanOrEqualTo(x => x.DataEmissione)
            .WithMessage("La scadenza non può precedere l'emissione.");

        RuleFor(x => x.Note)
            .MaximumLength(500)
            .WithMessage("Le note non possono superare 500 caratteri.");

        RuleFor(x => x.MeseRiferimento)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Il mese di riferimento è obbligatorio.")
            .Matches(@"^\d{4}/(0[1-9]|1[0-2])$")
            .WithMessage("Il mese di riferimento deve avere il formato AAAA/MM (es. 2026/01).")
            .MustAsync(async (cmd, mese, ct) =>
                !await db.Fatture.AnyAsync(
                    f => f.Id != cmd.Id &&
                         f.MeseRiferimento == mese,
                    ct))
            .WithMessage("Esiste già un'altra fattura per questo mese.");
    }
}