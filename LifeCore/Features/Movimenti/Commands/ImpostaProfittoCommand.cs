using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Movimenti.Commands;

/// <summary>
/// Registra il profitto (o la perdita) attuale di un deposito, letto nell'app della banca.
/// </summary>
/// <param name="Profitto">Guadagno positivo o perdita negativa rispetto al versato.</param>
/// <param name="Data">Giorno della lettura.</param>
/// <param name="ContoId">Deposito; di default il deposito ETF.</param>
public record ImpostaProfittoCommand(
    decimal Profitto,
    DateOnly Data,
    int ContoId = Conto.IdDeposito) : IRequest;

/// <summary>
/// Salva un nuovo profitto: lo storico resta, vale l'ultimo.
/// </summary>
public class ImpostaProfittoHandler(AppDbContext db) : IRequestHandler<ImpostaProfittoCommand>
{
    public async Task Handle(ImpostaProfittoCommand cmd, CancellationToken ct)
    {
        db.ProfittiDeposito.Add(new ProfittoDeposito
        {
            ContoId = cmd.ContoId,
            Data = cmd.Data,
            Profitto = cmd.Profitto
        });

        await db.SaveChangesAsync(ct);
    }
}

/// <summary>
/// Il profitto vale solo per un deposito di investimento, e la perdita
/// non può superare il versato: un ETF non vale meno di zero.
/// </summary>
public class ImpostaProfittoValidator : AbstractValidator<ImpostaProfittoCommand>
{
    public ImpostaProfittoValidator(AppDbContext db, CalcoloSaldi calcolo)
    {
        RuleFor(x => x.Data)
            .NotEqual(default(DateOnly))
            .WithMessage("La data è obbligatoria.");

        RuleFor(x => x.Profitto)
            .PrecisionScale(18, 2, false)
            .WithMessage("Il profitto può avere al massimo 2 decimali.");

        RuleFor(x => x.ContoId)
            .MustAsync(async (id, ct) => await db.Conti.AnyAsync(c => c.Id == id && c.Tipo == TipoConto.Investimento, ct))
            .WithMessage("Il profitto si può inserire solo per un deposito di investimento.")
            .DependentRules(() =>
            {
                RuleFor(x => x)
                    .MustAsync(async (cmd, ct) =>
                    {
                        var versato = (await calcolo.SaldiAsync(null, ct)).Single(s => s.Conto.Id == cmd.ContoId).Saldo;
                        return versato + cmd.Profitto >= 0;
                    })
                    .WithName(nameof(ImpostaProfittoCommand.Profitto))
                    .WithMessage("La perdita non può superare il capitale versato.");
            });
    }
}
