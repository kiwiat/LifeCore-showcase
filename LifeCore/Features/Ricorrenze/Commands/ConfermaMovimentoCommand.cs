using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using MediatR;

namespace LifeCore.Features.Ricorrenze.Commands;

/// <summary>
/// Conferma una proposta, eventualmente correggendo importo e data.
/// </summary>
/// <param name="Id">Identificativo della proposta (preso dalla route).</param>
/// <param name="Importo">Importo effettivo; <see langword="null"/> per quello proposto.</param>
/// <param name="Data">Data effettiva; <see langword="null"/> per quella della scadenza.</param>
public record ConfermaMovimentoCommand(int Id, decimal? Importo, DateOnly? Data)
    : IRequest<bool>;

/// <summary>
/// Trasforma una proposta in un movimento registrato.
/// </summary>
public class ConfermaMovimentoHandler(AppDbContext db)
    : IRequestHandler<ConfermaMovimentoCommand, bool>
{
    /// <summary>
    /// Registra il movimento ed elimina la proposta.
    /// </summary>
    /// <returns><see langword="false"/> se la proposta non esiste più.</returns>
    public async Task<bool> Handle(ConfermaMovimentoCommand cmd, CancellationToken ct)
    {
        var proposta = await db.MovimentiDaConfermare.FindAsync([cmd.Id], ct);

        if (proposta is null)
            return false;

        Movimento movimento = new()
        {
            Tipo = proposta.Tipo,
            Data = cmd.Data ?? proposta.Data,
            Importo = cmd.Importo ?? proposta.Importo,
            Descrizione = proposta.Descrizione,
            CategoriaId = proposta.CategoriaId,
            Note = proposta.Note,
            Origine = OrigineMovimento.Ricorrenza,
            RicorrenzaId = proposta.RicorrenzaId,
            Occorrenza = proposta.Occorrenza,
            ContoId = proposta.ContoId,
            ContoDestinazioneId = proposta.ContoDestinazioneId
        };

        // Sull'importo confermato, che può essere diverso da quello proposto.
        movimento.ImpostaPagamentoCarta(proposta.ApplicaRoundUp, proposta.ApplicaSaveback);

        db.Movimenti.Add(movimento);
        db.MovimentiDaConfermare.Remove(proposta);

        await db.SaveChangesAsync(ct);

        return true;
    }
}

/// <summary>
/// Salta una proposta: quella scadenza non verrà registrata né riproposta.
/// </summary>
/// <param name="Id">Identificativo della proposta.</param>
public record SaltaMovimentoCommand(int Id) : IRequest<bool>;

/// <summary>
/// Gestisce il salto di una proposta.
/// </summary>
public class SaltaMovimentoHandler(AppDbContext db)
    : IRequestHandler<SaltaMovimentoCommand, bool>
{
    /// <summary>
    /// Elimina la proposta senza registrare il movimento.
    /// </summary>
    /// <returns><see langword="false"/> se la proposta non esiste più.</returns>
    public async Task<bool> Handle(SaltaMovimentoCommand cmd, CancellationToken ct)
    {
        var proposta = await db.MovimentiDaConfermare.FindAsync([cmd.Id], ct);

        if (proposta is null)
            return false;

        db.MovimentiDaConfermare.Remove(proposta);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
