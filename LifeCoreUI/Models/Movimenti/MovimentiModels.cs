using LifeCore.Features.Movimenti.Enums;

namespace LifeCoreUI.Models.Movimenti;

public record MovimentoDto(
    int Id,
    TipoMovimento Tipo,
    DateOnly Data,
    decimal Importo,
    string Descrizione,
    int CategoriaId,
    string Categoria,
    string? Note,
    OrigineMovimento Origine,
    int? FatturaId,
    bool ApplicaRoundUp,
    decimal RoundUp,
    bool ApplicaSaveback,
    decimal Saveback,
    int ContoId,
    string Conto,
    int? ContoDestinazioneId,
    string? ContoDestinazione);

public record MovimentiPaginatiDto(
    List<MovimentoDto> Elementi,
    int TotaleElementi,
    decimal TotaleEntrate,
    decimal TotaleUscite,
    decimal TotaleRoundUp,
    decimal TotaleTrasferimenti = 0,
    decimal TotaleSaveback = 0);

/// <summary>
/// Saldi dei conti (liquidità e deposito ETF) e patrimonio totale.
/// </summary>
public record SaldoDto(List<SaldoContoDto> Conti, decimal Patrimonio, decimal PatrimonioVersato = 0)
{
    public SaldoContoDto? Liquidita => Conti.FirstOrDefault(c => c.Tipo == TipoConto.Liquidita);

    public SaldoContoDto? Deposito => Conti.FirstOrDefault(c => c.Tipo == TipoConto.Investimento);
}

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

public record CategoriaDto(int Id, string Nome, TipoMovimento Tipo);

/// <summary>
/// Dati inviati all'API per creare o modificare un movimento.
/// </summary>
public record SalvaMovimentoRequest(
    TipoMovimento Tipo,
    DateOnly Data,
    decimal Importo,
    string Descrizione,
    int CategoriaId,
    string? Note,
    bool ApplicaRoundUp,
    bool ApplicaSaveback,
    int ContoId,
    int? ContoDestinazioneId);

/// <summary>
/// Filtri e paginazione per la ricerca dei movimenti.
/// </summary>
public record FiltroMovimentiRequest(
    TipoMovimento? Tipo = null,
    int? CategoriaId = null,
    DateOnly? Dal = null,
    DateOnly? Al = null,
    string? Testo = null,
    int Pagina = 1,
    int DimensionePagina = 25,
    int? ContoId = null);
