namespace LifeCore.Features.Statistiche.Queries;

/// <summary>
/// Statistiche di un mese, con confronti, andamento e ricorrenze.
/// </summary>
/// <param name="Anno">Anno del mese analizzato.</param>
/// <param name="Mese">Mese analizzato (1-12).</param>
/// <param name="MeseAnalizzato">Totali del mese.</param>
/// <param name="MesePrecedente">Totali del mese prima.</param>
/// <param name="MediaTreMesi">Media dei tre mesi precedenti.</param>
/// <param name="Previsione">Stima di fine mese; solo per il mese in corso.</param>
/// <param name="Andamento">Ultimi 12 mesi, fino al mese analizzato compreso.</param>
/// <param name="UscitePerCategoria">Uscite del mese per categoria, dalla più alta.</param>
/// <param name="SpesePiuGrandi">Le cinque uscite più grandi del mese.</param>
/// <param name="Ricorrenti">Impegni fissi ricavati dalle ricorrenze attive.</param>
/// <param name="Investimenti">Capitale versato nel deposito ETF (PAC, round-up, saveback).</param>
public record StatisticheDto(
    int Anno,
    int Mese,
    RiepilogoMeseDto MeseAnalizzato,
    RiepilogoMeseDto MesePrecedente,
    RiepilogoMeseDto MediaTreMesi,
    PrevisioneDto? Previsione,
    List<AndamentoMeseDto> Andamento,
    List<CategoriaSpesaDto> UscitePerCategoria,
    List<SpesaDto> SpesePiuGrandi,
    RicorrentiDto Ricorrenti,
    InvestimentiDto Investimenti);

/// <summary>
/// Entrate, uscite e risparmio di un periodo.
/// </summary>
/// <param name="Risparmio">
/// Entrate + saveback - uscite: quanto è cresciuto il patrimonio.
/// Trasferimenti e round-up non c'entrano, spostano soldi tra i propri conti.
/// </param>
/// <param name="TassoRisparmio">Percentuale delle entrate (saveback compreso) risparmiata; <see langword="null"/> senza entrate.</param>
/// <param name="RoundUp">Round-up versati nel deposito.</param>
/// <param name="Saveback">Saveback versato dalla banca nel deposito.</param>
/// <param name="Investito">Capitale messo nel deposito: trasferimenti netti, round-up e saveback.</param>
public record RiepilogoMeseDto(
    decimal Entrate,
    decimal Uscite,
    decimal Risparmio,
    decimal? TassoRisparmio,
    decimal RoundUp = 0,
    decimal Saveback = 0,
    decimal Investito = 0);

/// <summary>
/// Stima del risparmio a fine mese.
/// </summary>
/// <param name="EntrateAttese">Entrate delle ricorrenze ancora da registrare nel mese.</param>
/// <param name="UsciteRicorrentiAttese">Uscite delle ricorrenze ancora da registrare nel mese.</param>
/// <param name="MediaGiornalieraVariabile">Media giornaliera delle uscite inserite a mano (ultimi 90 giorni).</param>
/// <param name="GiorniRimanenti">Giorni che mancano alla fine del mese.</param>
/// <param name="UsciteVariabiliStimate">Media giornaliera × giorni rimanenti.</param>
/// <param name="RisparmioPrevisto">Risparmio stimato a fine mese.</param>
public record PrevisioneDto(
    decimal EntrateAttese,
    decimal UsciteRicorrentiAttese,
    decimal MediaGiornalieraVariabile,
    int GiorniRimanenti,
    decimal UsciteVariabiliStimate,
    decimal RisparmioPrevisto);

/// <summary>
/// Un mese dell'andamento.
/// </summary>
/// <param name="MediaMobileRisparmio">Media del risparmio di questo mese e dei due precedenti.</param>
/// <param name="SaldoFineMese">Saldo della liquidità all'ultimo giorno del mese.</param>
/// <param name="RoundUp">Round-up investiti nel mese.</param>
/// <param name="SaldoDepositoFineMese">Capitale versato nel deposito all'ultimo giorno del mese.</param>
/// <param name="Investito">Capitale messo nel deposito nel mese.</param>
public record AndamentoMeseDto(
    int Anno,
    int Mese,
    decimal Entrate,
    decimal Uscite,
    decimal Risparmio,
    decimal? TassoRisparmio,
    decimal MediaMobileRisparmio,
    decimal SaldoFineMese,
    decimal RoundUp,
    decimal SaldoDepositoFineMese = 0,
    decimal Investito = 0);

/// <summary>
/// Uscite di una categoria nel mese, confrontate con la sua media.
/// </summary>
/// <param name="MediaTreMesi">Media mensile della categoria nei tre mesi precedenti.</param>
public record CategoriaSpesaDto(
    int CategoriaId,
    string Nome,
    decimal Totale,
    decimal MediaTreMesi);

/// <summary>
/// Una singola uscita.
/// </summary>
public record SpesaDto(
    int Id,
    DateOnly Data,
    string Descrizione,
    string Categoria,
    decimal Importo);

/// <summary>
/// Impegni fissi ricavati dalle ricorrenze attive.
/// Le ricorrenze annuali contano per un dodicesimo al mese.
/// </summary>
/// <param name="UsciteMensili">Uscite ricorrenti in un mese.</param>
/// <param name="EntrateMensili">Entrate ricorrenti in un mese.</param>
/// <param name="MargineMensile">Entrate ricorrenti - uscite ricorrenti.</param>
/// <param name="SenzaFine">Uscite ricorrenti senza fine, con il costo annuo.</param>
/// <param name="Rate">Ricorrenze di uscita con un numero di scadenze, con il residuo.</param>
public record RicorrentiDto(
    decimal UsciteMensili,
    decimal EntrateMensili,
    decimal MargineMensile,
    List<CostoAnnuoDto> SenzaFine,
    List<RataResiduaDto> Rate);

/// <summary>
/// Costo in un anno di una ricorrenza senza fine.
/// </summary>
public record CostoAnnuoDto(int RicorrenzaId, string Descrizione, decimal CostoAnnuo);

/// <summary>
/// Quanto resta da pagare di una ricorrenza a rate.
/// </summary>
public record RataResiduaDto(
    int RicorrenzaId,
    string Descrizione,
    int RateRimanenti,
    int RateTotali,
    decimal Residuo,
    DateOnly UltimaRata);

/// <summary>
/// Capitale messo nel deposito ETF, fino alla fine del mese analizzato.
/// Conta il versato, non il valore di mercato (che resta nell'app della banca).
/// </summary>
/// <param name="VersatoMese">Trasferimenti netti verso il deposito nel mese (PAC, versamenti extra).</param>
/// <param name="RoundUpMese">Round-up del mese.</param>
/// <param name="SavebackMese">Saveback del mese.</param>
/// <param name="InvestitoMese">Totale del mese.</param>
/// <param name="InvestitoAnno">Dall'inizio dell'anno del mese analizzato.</param>
/// <param name="InvestitoTotale">Da sempre (dalla data del saldo iniziale del deposito).</param>
/// <param name="CapitaleDeposito">Capitale nel deposito a fine mese: saldo iniziale + versato.</param>
public record InvestimentiDto(
    decimal VersatoMese,
    decimal RoundUpMese,
    decimal SavebackMese,
    decimal InvestitoMese,
    decimal InvestitoAnno,
    decimal InvestitoTotale,
    decimal CapitaleDeposito);
