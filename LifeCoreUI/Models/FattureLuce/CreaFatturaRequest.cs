
namespace LifeCoreUI.Models.FattureLuce;

public record CreaFatturaRequest(
    TipoFattura Tipo,
    string MeseRiferimento,
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note);