using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Auto.Commands;

/// <summary>
/// Aggiunge (Id <see langword="null"/>) o rinomina una voce della checklist.
/// </summary>
public record SalvaVoceControlloCommand(int? Id, int VeicoloId, string Nome) : IRequest<int?>;

public class SalvaVoceControlloHandler(AppDbContext db) : IRequestHandler<SalvaVoceControlloCommand, int?>
{
    public async Task<int?> Handle(SalvaVoceControlloCommand cmd, CancellationToken ct)
    {
        VoceControllo? voce;

        if (cmd.Id is { } id)
        {
            voce = await db.VociControllo.FirstOrDefaultAsync(v => v.Id == id && v.VeicoloId == cmd.VeicoloId, ct);

            if (voce is null)
                return null;
        }
        else
        {
            var ordine = await db.VociControllo.Where(v => v.VeicoloId == cmd.VeicoloId).MaxAsync(v => (int?)v.Ordine, ct) ?? -1;
            voce = new VoceControllo { VeicoloId = cmd.VeicoloId, Ordine = ordine + 1 };
            db.VociControllo.Add(voce);
        }

        voce.Nome = cmd.Nome.Trim();
        await db.SaveChangesAsync(ct);

        return voce.Id;
    }
}

public class SalvaVoceControlloValidator : AbstractValidator<SalvaVoceControlloCommand>
{
    public SalvaVoceControlloValidator(AppDbContext db)
    {
        RuleFor(x => x.VeicoloId).MustAsync((id, ct) => db.Veicoli.AnyAsync(v => v.Id == id, ct)).WithMessage("Il veicolo non esiste.");
        RuleFor(x => x.Nome).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Il nome è obbligatorio.")
            .MaximumLength(100).WithMessage("Il nome non può superare 100 caratteri.");
    }
}

/// <summary>
/// Toglie una voce dalla checklist, con i suoi esiti passati.
/// </summary>
public record EliminaVoceControlloCommand(int Id) : IRequest<bool>;

public class EliminaVoceControlloHandler(AppDbContext db) : IRequestHandler<EliminaVoceControlloCommand, bool>
{
    public async Task<bool> Handle(EliminaVoceControlloCommand cmd, CancellationToken ct)
    {
        var voce = await db.VociControllo.FindAsync([cmd.Id], ct);

        if (voce is null)
            return false;

        db.EsitiControllo.RemoveRange(db.EsitiControllo.Where(e => e.VoceId == cmd.Id));
        db.VociControllo.Remove(voce);
        await db.SaveChangesAsync(ct);

        return true;
    }
}

/// <summary>
/// Esito di una voce in un giro di controllo.
/// </summary>
public record EsitoVoceDto(int VoceId, EsitoControllo Esito, string? Nota);

/// <summary>
/// Registra un giro di controllo con l'esito delle voci controllate (non serve controllarle tutte).
/// </summary>
public record RegistraControlloCommand(int VeicoloId, DateOnly Data, int? Km, string? Note, List<EsitoVoceDto> Esiti) : IRequest<int>;

public class RegistraControlloHandler(AppDbContext db) : IRequestHandler<RegistraControlloCommand, int>
{
    public async Task<int> Handle(RegistraControlloCommand cmd, CancellationToken ct)
    {
        ControlloVeicolo controllo = new()
        {
            VeicoloId = cmd.VeicoloId,
            Data = cmd.Data,
            Km = cmd.Km,
            Note = cmd.Note,
            Esiti = cmd.Esiti.Select(e => new EsitoVoceControllo { VoceId = e.VoceId, Esito = e.Esito, Nota = e.Nota?.Trim() }).ToList()
        };

        db.ControlliVeicolo.Add(controllo);
        await db.SaveChangesAsync(ct);

        return controllo.Id;
    }
}

public class RegistraControlloValidator : AbstractValidator<RegistraControlloCommand>
{
    public RegistraControlloValidator(AppDbContext db)
    {
        RuleFor(x => x.VeicoloId).MustAsync((id, ct) => db.Veicoli.AnyAsync(v => v.Id == id, ct)).WithMessage("Il veicolo non esiste.");
        RuleFor(x => x.Data).NotEqual(default(DateOnly)).WithMessage("La data è obbligatoria.");
        RuleFor(x => x.Km).InclusiveBetween(0, 5_000_000).WithMessage("I km non sono validi.");
        RuleFor(x => x.Esiti).NotEmpty().WithMessage("Indica l'esito di almeno una voce.");
        RuleForEach(x => x.Esiti).ChildRules(e => e.RuleFor(v => v.Esito).IsInEnum().WithMessage("Esito non valido."));
        RuleFor(x => x)
            .MustAsync(async (cmd, ct) =>
            {
                var voci = cmd.Esiti.Select(e => e.VoceId).Distinct().ToList();
                return voci.Count == cmd.Esiti.Count &&
                       await db.VociControllo.CountAsync(v => v.VeicoloId == cmd.VeicoloId && voci.Contains(v.Id), ct) == voci.Count;
            })
            .WithName(nameof(RegistraControlloCommand.Esiti))
            .WithMessage("Le voci controllate non sono valide per questo veicolo.");
    }
}

public record EliminaControlloCommand(int Id) : IRequest<bool>;

public class EliminaControlloHandler(AppDbContext db) : IRequestHandler<EliminaControlloCommand, bool>
{
    public async Task<bool> Handle(EliminaControlloCommand cmd, CancellationToken ct)
    {
        var controllo = await db.ControlliVeicolo.FindAsync([cmd.Id], ct);

        if (controllo is null)
            return false;

        db.ControlliVeicolo.Remove(controllo);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
