using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Candidature.Commands;

/// <summary>
/// Aggiunge una voce al diario di una candidatura: telefonata, email, colloquio, nota…
/// </summary>
/// <param name="CandidaturaId">Candidatura a cui appartiene la voce.</param>
/// <param name="Data">Giorno e ora dell'evento.</param>
/// <param name="Tipo">Tipo di evento; il cambio di stato lo registra l'app.</param>
/// <param name="Persona">Con chi, facoltativo.</param>
/// <param name="Testo">Cosa è successo o cosa ci si è detti.</param>
public record AggiungiEventoCandidaturaCommand(
    int CandidaturaId,
    DateTime Data,
    TipoEventoCandidatura Tipo,
    string? Persona,
    string Testo) : IRequest<int?>;

/// <summary>
/// Aggiunge la voce; <see langword="null"/> se la candidatura non esiste.
/// </summary>
public class AggiungiEventoCandidaturaHandler(AppDbContext db)
    : IRequestHandler<AggiungiEventoCandidaturaCommand, int?>
{
    public async Task<int?> Handle(AggiungiEventoCandidaturaCommand cmd, CancellationToken ct)
    {
        if (!await db.Candidatura.AnyAsync(c => c.Id == cmd.CandidaturaId, ct))
            return null;

        var evento = new EventoCandidatura
        {
            CandidaturaId = cmd.CandidaturaId,
            Data = cmd.Data,
            Tipo = cmd.Tipo,
            Persona = string.IsNullOrWhiteSpace(cmd.Persona) ? null : cmd.Persona.Trim(),
            Testo = cmd.Testo.Trim()
        };

        db.EventiCandidatura.Add(evento);
        await db.SaveChangesAsync(ct);

        return evento.Id;
    }
}

public class AggiungiEventoCandidaturaValidator : AbstractValidator<AggiungiEventoCandidaturaCommand>
{
    public AggiungiEventoCandidaturaValidator()
    {
        RuleFor(x => x.Data)
            .NotEqual(default(DateTime))
            .WithMessage("La data è obbligatoria.");

        RuleFor(x => x.Tipo)
            .IsInEnum()
            .NotEqual(TipoEventoCandidatura.CambioStato)
            .WithMessage("Il cambio di stato si registra cambiando lo stato della candidatura.");

        RuleFor(x => x.Persona)
            .MaximumLength(200)
            .When(x => x.Persona is not null);

        RuleFor(x => x.Testo)
            .NotEmpty()
            .WithMessage("Scrivi cosa è successo.")
            .MaximumLength(4000);
    }
}

/// <summary>
/// Elimina una voce del diario.
/// </summary>
public record EliminaEventoCandidaturaCommand(int Id) : IRequest<bool>;

/// <summary>
/// Elimina la voce; <see langword="false"/> se non esiste.
/// </summary>
public class EliminaEventoCandidaturaHandler(AppDbContext db)
    : IRequestHandler<EliminaEventoCandidaturaCommand, bool>
{
    public async Task<bool> Handle(EliminaEventoCandidaturaCommand cmd, CancellationToken ct)
    {
        var evento = await db.EventiCandidatura.FirstOrDefaultAsync(e => e.Id == cmd.Id, ct);

        if (evento is null)
            return false;

        db.EventiCandidatura.Remove(evento);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
