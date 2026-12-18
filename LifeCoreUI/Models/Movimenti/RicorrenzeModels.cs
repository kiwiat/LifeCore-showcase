using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Ricorrenze.Enums;

namespace LifeCoreUI.Models.Movimenti;

public record RicorrenzaDto(
    int Id,
    string Descrizione,
    TipoMovimento Tipo,
    decimal Importo,
    int CategoriaId,
    string Categoria,
    string? Note,
    FrequenzaRicorrenza Frequenza,
    DateOnly DataInizio,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    int OccorrenzeGenerate,
    bool Attiva,
    DateOnly? ProssimaData,
    bool ApplicaRoundUp,
    bool ApplicaSaveback,
    int ContoId,
    int? ContoDestinazioneId);

public record CreaRicorrenzaRequest(
    string Descrizione,
    TipoMovimento Tipo,
    decimal Importo,
    int CategoriaId,
    string? Note,
    FrequenzaRicorrenza Frequenza,
    DateOnly DataInizio,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    bool ApplicaRoundUp,
    bool ApplicaSaveback,
    int ContoId,
    int? ContoDestinazioneId);

public record ModificaRicorrenzaRequest(
    string Descrizione,
    decimal Importo,
    int CategoriaId,
    string? Note,
    int? NumeroOccorrenze,
    DateOnly? DataFine,
    bool Automatica,
    bool ApplicaRoundUp,
    bool ApplicaSaveback);

public record MovimentoDaConfermareDto(
    int Id,
    int RicorrenzaId,
    DateOnly Data,
    TipoMovimento Tipo,
    decimal Importo,
    string Descrizione,
    string Categoria,
    bool ApplicaRoundUp,
    bool ApplicaSaveback);
