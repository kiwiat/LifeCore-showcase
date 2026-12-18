using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Services;
using MediatR;

namespace LifeCore.Features.Movimenti.Queries;

/// <summary>
/// Richiede i saldi dei conti e il patrimonio.
/// </summary>
public record GetSaldoQuery : IRequest<SaldoDto>;

/// <summary>
/// Saldi dei conti e patrimonio totale (somma dei saldi).
/// </summary>
/// <param name="Conti">Liquidità e deposito, nell'ordine.</param>
/// <param name="Patrimonio">Somma dei valori: liquidità + versato nel deposito + ultimo profitto.</param>
/// <param name="PatrimonioVersato">Come <paramref name="Patrimonio"/> ma senza profitto: solo quello che hai messo da parte.</param>
public record SaldoDto(List<SaldoContoDto> Conti, decimal Patrimonio, decimal PatrimonioVersato = 0)
{
    /// <summary>
    /// Saldo del conto liquidità (quello di stipendio e spese).
    /// </summary>
    public decimal Liquidita => Conti.Where(c => c.Tipo == TipoConto.Liquidita).Sum(c => c.Saldo);
}

/// <summary>
/// Saldo di un conto: <c>SaldoIniziale + Entrate - Uscite + TrasferitoIn - TrasferitoOut - RoundUpOut + RoundUpIn + SavebackIn</c>.
/// </summary>
/// <param name="DataSaldoIniziale">I movimenti precedenti non contano: sono già nel saldo iniziale.</param>
public record SaldoContoDto(
    int Id,
    string Nome,
    TipoConto Tipo,
    decimal SaldoIniziale,
    DateOnly? DataSaldoIniziale,
    decimal Entrate,
    decimal Uscite,
    decimal TrasferitoIn,
    decimal TrasferitoOut,
    decimal RoundUpOut,
    decimal RoundUpIn,
    decimal SavebackIn,
    decimal Saldo,
    decimal? Profitto = null,
    DateOnly? DataProfitto = null,
    decimal Valore = 0);

/// <summary>
/// Calcola i saldi dai movimenti, senza salvarli: così non vanno mai fuori sincronia.
/// </summary>
public class GetSaldoHandler(CalcoloSaldi calcolo)
    : IRequestHandler<GetSaldoQuery, SaldoDto>
{
    public async Task<SaldoDto> Handle(GetSaldoQuery query, CancellationToken ct)
    {
        var conti = (await calcolo.SaldiAsync(null, ct))
            .Select(s => new SaldoContoDto(
                s.Conto.Id,
                s.Conto.Nome,
                s.Conto.Tipo,
                s.Conto.SaldoIniziale,
                s.Conto.DataSaldoIniziale,
                s.Totali.Entrate,
                s.Totali.Uscite,
                s.Totali.TrasferitoIn,
                s.Totali.TrasferitoOut,
                s.Totali.RoundUpOut,
                s.Totali.RoundUpIn,
                s.Totali.SavebackIn,
                s.Saldo,
                s.Profitto?.Profitto,
                s.Profitto?.Data,
                s.Valore))
            .ToList();

        return new SaldoDto(conti, conti.Sum(c => c.Valore), conti.Sum(c => c.Saldo));
    }
}
