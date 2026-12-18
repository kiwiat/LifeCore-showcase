using LifeCoreUI.Models.FattureLuce;

namespace LifeCoreUI.Models.Fatture;

public record ModificaFatturaRequest(
    TipoFattura Tipo,
    string MeseRiferimento,
    decimal Importo,
    DateOnly DataEmissione,
    DateOnly DataScadenza,
    bool Pagata,
    string? Note);