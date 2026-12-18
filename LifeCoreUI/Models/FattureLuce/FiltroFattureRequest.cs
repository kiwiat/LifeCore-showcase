using LifeCore.Features.FattureLuce.Enums;

namespace LifeCoreUI.Models.FattureLuce;

/// <summary>
/// Rappresenta i filtri e l'ordinamento utilizzati per il recupero delle fatture.
/// </summary>
public record FiltroFattureRequest(
    TipoFattura? Tipo = null,
    bool? Pagata = null,
    string? MeseRiferimento = null,
    OrdinaFatturePer OrdinaPer = OrdinaFatturePer.DataEmissione,
    DirezioneOrdinamento Direzione = DirezioneOrdinamento.Desc);