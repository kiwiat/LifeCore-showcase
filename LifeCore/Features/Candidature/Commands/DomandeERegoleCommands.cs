using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Commands;

#region Domande da chiarire

/// <summary>
/// Aggiunge una cosa da chiarire a una candidatura ("contratto indeterminato?").
/// </summary>
public record AggiungiDomandaCandidaturaCommand(int CandidaturaId, string Testo) : IRequest<int?>;

/// <summary>
/// Aggiunge la domanda; <see langword="null"/> se la candidatura non esiste.
/// </summary>
public class AggiungiDomandaCandidaturaHandler(AppDbContext db)
    : IRequestHandler<AggiungiDomandaCandidaturaCommand, int?>
{
    public async Task<int?> Handle(AggiungiDomandaCandidaturaCommand cmd, CancellationToken ct)
    {
        if (!await db.Candidatura.AnyAsync(c => c.Id == cmd.CandidaturaId, ct))
            return null;

        var domanda = new DomandaCandidatura { CandidaturaId = cmd.CandidaturaId, Testo = cmd.Testo.Trim() };

        db.DomandeCandidatura.Add(domanda);
        await db.SaveChangesAsync(ct);

        return domanda.Id;
    }
}

public class AggiungiDomandaCandidaturaValidator : AbstractValidator<AggiungiDomandaCandidaturaCommand>
{
    public AggiungiDomandaCandidaturaValidator()
    {
        RuleFor(x => x.Testo)
            .NotEmpty()
            .WithMessage("Scrivi cosa c'è da chiarire.")
            .MaximumLength(500);
    }
}

/// <summary>
/// Segna una domanda come chiarita (o di nuovo aperta), con la risposta.
/// </summary>
public record AggiornaDomandaCandidaturaCommand(int Id, bool Chiarita, string? Risposta) : IRequest<bool>;

/// <summary>
/// Aggiorna la domanda; <see langword="false"/> se non esiste.
/// </summary>
public class AggiornaDomandaCandidaturaHandler(AppDbContext db)
    : IRequestHandler<AggiornaDomandaCandidaturaCommand, bool>
{
    public async Task<bool> Handle(AggiornaDomandaCandidaturaCommand cmd, CancellationToken ct)
    {
        var domanda = await db.DomandeCandidatura.FirstOrDefaultAsync(d => d.Id == cmd.Id, ct);

        if (domanda is null)
            return false;

        domanda.Chiarita = cmd.Chiarita;
        domanda.Risposta = string.IsNullOrWhiteSpace(cmd.Risposta) ? null : cmd.Risposta.Trim();

        await db.SaveChangesAsync(ct);

        return true;
    }
}

public class AggiornaDomandaCandidaturaValidator : AbstractValidator<AggiornaDomandaCandidaturaCommand>
{
    public AggiornaDomandaCandidaturaValidator()
    {
        RuleFor(x => x.Risposta)
            .MaximumLength(1000)
            .When(x => x.Risposta is not null);
    }
}

/// <summary>
/// Elimina una domanda.
/// </summary>
public record EliminaDomandaCandidaturaCommand(int Id) : IRequest<bool>;

public class EliminaDomandaCandidaturaHandler(AppDbContext db)
    : IRequestHandler<EliminaDomandaCandidaturaCommand, bool>
{
    public async Task<bool> Handle(EliminaDomandaCandidaturaCommand cmd, CancellationToken ct)
    {
        var domanda = await db.DomandeCandidatura.FirstOrDefaultAsync(d => d.Id == cmd.Id, ct);

        if (domanda is null)
            return false;

        db.DomandeCandidatura.Remove(domanda);
        await db.SaveChangesAsync(ct);

        return true;
    }
}

#endregion

#region Le mie regole

/// <summary>
/// Le regole che segui nella ricerca di lavoro; testo vuoto se non le hai ancora scritte.
/// </summary>
public record GetRegoleCandidatureQuery : IRequest<string>;

/// <summary>
/// Le regole come le restituisce l'API: un oggetto JSON e non testo nudo,
/// che ASP.NET Core manderebbe come text/plain (vuoto, se le regole non ci sono ancora).
/// </summary>
public record RegoleCandidatureDto(string Testo);

public class GetRegoleCandidatureHandler(AppDbContext db)
    : IRequestHandler<GetRegoleCandidatureQuery, string>
{
    public async Task<string> Handle(GetRegoleCandidatureQuery query, CancellationToken ct) =>
        await db.RegoleCandidature
            .Where(r => r.Id == RegoleCandidature.IdUnico)
            .Select(r => r.Testo)
            .FirstOrDefaultAsync(ct)
        ?? "";
}

/// <summary>
/// Salva le regole (una sola riga, creata la prima volta).
/// </summary>
public record SalvaRegoleCandidatureCommand(string Testo) : IRequest;

public class SalvaRegoleCandidatureHandler(AppDbContext db)
    : IRequestHandler<SalvaRegoleCandidatureCommand>
{
    public async Task Handle(SalvaRegoleCandidatureCommand cmd, CancellationToken ct)
    {
        var regole = await db.RegoleCandidature.FirstOrDefaultAsync(r => r.Id == RegoleCandidature.IdUnico, ct);

        if (regole is null)
        {
            regole = new RegoleCandidature();
            db.RegoleCandidature.Add(regole);
        }

        regole.Testo = cmd.Testo.Trim();

        await db.SaveChangesAsync(ct);
    }
}

public class SalvaRegoleCandidatureValidator : AbstractValidator<SalvaRegoleCandidatureCommand>
{
    public SalvaRegoleCandidatureValidator()
    {
        RuleFor(x => x.Testo)
            .NotNull()
            .MaximumLength(10000);
    }
}

#endregion
