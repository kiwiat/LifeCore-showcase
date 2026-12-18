using LifeCore.Features.Movimenti.Enums;

namespace LifeCore.Domain.Entities;

/// <summary>
/// Conto su cui vengono registrati i movimenti: il conto liquidità
/// e il deposito ETF, creati dalle migration.
/// Il saldo non viene salvato ma calcolato dai movimenti (vedi CalcoloSaldi).
/// </summary>
public class Conto
{
    /// <summary>
    /// Conto liquidità: stipendio e spese.
    /// </summary>
    public const int IdPrincipale = 1;

    /// <summary>
    /// Deposito ETF: riceve PAC (trasferimenti), round-up e saveback.
    /// </summary>
    public const int IdDeposito = 2;

    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public TipoConto Tipo { get; set; } = TipoConto.Liquidita;

    public decimal SaldoIniziale { get; set; }

    /// <summary>
    /// Data a cui si riferisce il saldo iniziale: i movimenti precedenti non contano per questo conto,
    /// perché sono già compresi nel saldo iniziale. <see langword="null"/>: contano tutti.
    /// </summary>
    public DateOnly? DataSaldoIniziale { get; set; }
}
