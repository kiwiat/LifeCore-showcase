using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Auto.Commands;

/// <summary>
/// Registra il chilometraggio letto sul cruscotto.
/// </summary>
public record AggiungiLetturaKmCommand(int VeicoloId, DateOnly Data, int Km) : IRequest<int>;

public class AggiungiLetturaKmHandler(AppDbContext db) : IRequestHandler<AggiungiLetturaKmCommand, int>
{
    public async Task<int> Handle(AggiungiLetturaKmCommand cmd, CancellationToken ct)
    {
        LetturaKm lettura = new() { VeicoloId = cmd.VeicoloId, Data = cmd.Data, Km = cmd.Km };
        db.LettureKm.Add(lettura);
        await db.SaveChangesAsync(ct);
        return lettura.Id;
    }
}

public class AggiungiLetturaKmValidator : AbstractValidator<AggiungiLetturaKmCommand>
{
    public AggiungiLetturaKmValidator(AppDbContext db)
    {
        RuleFor(x => x.VeicoloId).MustAsync((id, ct) => db.Veicoli.AnyAsync(v => v.Id == id, ct)).WithMessage("Il veicolo non esiste.");
        RuleFor(x => x.Data).NotEqual(default(DateOnly)).WithMessage("La data è obbligatoria.");
        RuleFor(x => x.Km).InclusiveBetween(0, 5_000_000).WithMessage("I km non sono validi.");
    }
}

public record EliminaLetturaKmCommand(int Id) : IRequest<bool>;

public class EliminaLetturaKmHandler(AppDbContext db) : IRequestHandler<EliminaLetturaKmCommand, bool>
{
    public async Task<bool> Handle(EliminaLetturaKmCommand cmd, CancellationToken ct)
    {
        var elemento = await db.LettureKm.FindAsync([cmd.Id], ct);

        if (elemento is null)
            return false;

        db.LettureKm.Remove(elemento);
        await db.SaveChangesAsync(ct);

        return true;
    }
}

/// <summary>
/// Crea (Id <see langword="null"/>) o modifica un intervento: tagliando, revisione, assicurazione, bollo...
/// </summary>
/// <param name="ValidoFino">Fino a quando vale (assicurazione, bollo) o prossima scadenza indicata a mano.</param>
/// <returns>L'id dell'intervento, o <see langword="null"/> se da modificare e non esiste.</returns>
public record SalvaInterventoCommand(
    int? Id,
    int VeicoloId,
    TipoIntervento Tipo,
    DateOnly Data,
    int? Km,
    string? Luogo,
    decimal? Costo,
    string? Descrizione,
    string? Esito,
    DateOnly? ValidoFino,
    string? Note) : IRequest<int?>;

public class SalvaInterventoHandler(AppDbContext db) : IRequestHandler<SalvaInterventoCommand, int?>
{
    public async Task<int?> Handle(SalvaInterventoCommand cmd, CancellationToken ct)
    {
        InterventoVeicolo? intervento;

        if (cmd.Id is { } id)
        {
            intervento = await db.InterventiVeicolo.FirstOrDefaultAsync(i => i.Id == id && i.VeicoloId == cmd.VeicoloId, ct);

            if (intervento is null)
                return null;
        }
        else
        {
            intervento = new InterventoVeicolo { VeicoloId = cmd.VeicoloId };
            db.InterventiVeicolo.Add(intervento);
        }

        intervento.Tipo = cmd.Tipo;
        intervento.Data = cmd.Data;
        intervento.Km = cmd.Km;
        intervento.Luogo = cmd.Luogo?.Trim();
        intervento.Costo = cmd.Costo;
        intervento.Descrizione = cmd.Descrizione?.Trim();
        intervento.Esito = cmd.Esito?.Trim();
        intervento.ValidoFino = cmd.ValidoFino;
        intervento.Note = cmd.Note;

        await db.SaveChangesAsync(ct);

        return intervento.Id;
    }
}

public class SalvaInterventoValidator : AbstractValidator<SalvaInterventoCommand>
{
    public SalvaInterventoValidator(AppDbContext db)
    {
        RuleFor(x => x.VeicoloId).MustAsync((id, ct) => db.Veicoli.AnyAsync(v => v.Id == id, ct)).WithMessage("Il veicolo non esiste.");
        RuleFor(x => x.Tipo).IsInEnum().WithMessage("Il tipo di intervento non è valido.");
        RuleFor(x => x.Data).NotEqual(default(DateOnly)).WithMessage("La data è obbligatoria.");
        RuleFor(x => x.Km).InclusiveBetween(0, 5_000_000).WithMessage("I km non sono validi.");
        RuleFor(x => x.Costo).GreaterThanOrEqualTo(0).WithMessage("Il costo non può essere negativo.")
            .PrecisionScale(18, 2, false).WithMessage("Il costo può avere al massimo 2 decimali.");
        RuleFor(x => x.ValidoFino).GreaterThanOrEqualTo(x => x.Data).When(x => x.ValidoFino.HasValue)
            .WithMessage("La scadenza non può precedere la data dell'intervento.");
        RuleFor(x => x.Luogo).MaximumLength(200).WithMessage("Il luogo non può superare 200 caratteri.");
        RuleFor(x => x.Descrizione).MaximumLength(500).WithMessage("La descrizione non può superare 500 caratteri.");
        RuleFor(x => x.Esito).MaximumLength(100).WithMessage("L'esito non può superare 100 caratteri.");
        RuleFor(x => x.Note).MaximumLength(1000).WithMessage("Le note non possono superare 1000 caratteri.");
    }
}

public record EliminaInterventoCommand(int Id) : IRequest<bool>;

public class EliminaInterventoHandler(AppDbContext db) : IRequestHandler<EliminaInterventoCommand, bool>
{
    public async Task<bool> Handle(EliminaInterventoCommand cmd, CancellationToken ct)
    {
        var elemento = await db.InterventiVeicolo.FindAsync([cmd.Id], ct);

        if (elemento is null)
            return false;

        db.InterventiVeicolo.Remove(elemento);
        await db.SaveChangesAsync(ct);

        return true;
    }
}

/// <summary>
/// Crea (Id <see langword="null"/>) o modifica un oggetto a bordo.
/// </summary>
public record SalvaOggettoCommand(int? Id, int VeicoloId, string Nome, bool Presente, DateOnly? Scadenza, string? Note) : IRequest<int?>;

public class SalvaOggettoHandler(AppDbContext db) : IRequestHandler<SalvaOggettoCommand, int?>
{
    public async Task<int?> Handle(SalvaOggettoCommand cmd, CancellationToken ct)
    {
        OggettoABordo? oggetto;

        if (cmd.Id is { } id)
        {
            oggetto = await db.OggettiABordo.FirstOrDefaultAsync(o => o.Id == id && o.VeicoloId == cmd.VeicoloId, ct);

            if (oggetto is null)
                return null;
        }
        else
        {
            oggetto = new OggettoABordo { VeicoloId = cmd.VeicoloId };
            db.OggettiABordo.Add(oggetto);
        }

        oggetto.Nome = cmd.Nome.Trim();
        oggetto.Presente = cmd.Presente;
        oggetto.Scadenza = cmd.Scadenza;
        oggetto.Note = cmd.Note;

        await db.SaveChangesAsync(ct);

        return oggetto.Id;
    }
}

public class SalvaOggettoValidator : AbstractValidator<SalvaOggettoCommand>
{
    public SalvaOggettoValidator(AppDbContext db)
    {
        RuleFor(x => x.VeicoloId).MustAsync((id, ct) => db.Veicoli.AnyAsync(v => v.Id == id, ct)).WithMessage("Il veicolo non esiste.");
        RuleFor(x => x.Nome).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Il nome è obbligatorio.")
            .MaximumLength(100).WithMessage("Il nome non può superare 100 caratteri.");
        RuleFor(x => x.Note).MaximumLength(500).WithMessage("Le note non possono superare 500 caratteri.");
    }
}

public record EliminaOggettoCommand(int Id) : IRequest<bool>;

public class EliminaOggettoHandler(AppDbContext db) : IRequestHandler<EliminaOggettoCommand, bool>
{
    public async Task<bool> Handle(EliminaOggettoCommand cmd, CancellationToken ct)
    {
        var elemento = await db.OggettiABordo.FindAsync([cmd.Id], ct);

        if (elemento is null)
            return false;

        db.OggettiABordo.Remove(elemento);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
