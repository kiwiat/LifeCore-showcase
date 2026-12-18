namespace LifeCore.Domain.Entities;

/// <summary>
/// Una candidatura per una posizione di lavoro, con il suo diario (vedi Docs/Candidature.md).
/// </summary>
public class Candidatura
{
    public int Id { get; set; }

    public DateOnly DataCandidatura { get; set; }

    public required string Azienda { get; set; }

    public required string Ruolo { get; set; }

    /// <summary>
    /// Da dove arriva: portale (LinkedIn, Indeed…), passaparola, sito dell'azienda.
    /// </summary>
    public required string Portale { get; set; }

    /// <summary>
    /// Assunzione diretta, consulenza o tramite headhunter.
    /// </summary>
    public TipoRapporto? Tipo { get; set; }

    /// <summary>
    /// Per una consulenza, il cliente dove si andrebbe a lavorare (per esempio Reply).
    /// Due candidature in corso con lo stesso cliente sono una doppia candidatura da evitare.
    /// </summary>
    public string? ClienteFinale { get; set; }

    /// <summary>
    /// Agenzia di recruiting o headhunter, se non è diretta con l'azienda.
    /// </summary>
    public string? Agenzia { get; set; }

    /// <summary>
    /// Persona di riferimento: "Giulia (recruiter)".
    /// </summary>
    public string? Referente { get; set; }

    public StatoCandidatura Stato { get; set; }

    public string? Sede { get; set; }

    public ModalitaLavoro? Modalita { get; set; }

    /// <summary>
    /// Chilometri da casa alla sede, per chi va in sede con l'auto.
    /// </summary>
    public int? DistanzaKm { get; set; }

    /// <summary>
    /// RAL minima del range dell'annuncio.
    /// </summary>
    public decimal? RalAnnuncioMin { get; set; }

    /// <summary>
    /// RAL massima del range dell'annuncio.
    /// </summary>
    public decimal? RalAnnuncioMax { get; set; }

    /// <summary>
    /// RAL che hai indicato tu: va tenuta coerente tra le candidature.
    /// </summary>
    public decimal? RalIndicata { get; set; }

    /// <summary>
    /// RAL lorda annua proposta dall'azienda o dal recruiter.
    /// </summary>
    public decimal? RalProposta { get; set; }

    /// <summary>
    /// Contratto, CCNL, buoni pasto, polizza, benefit…
    /// </summary>
    public string? Condizioni { get; set; }

    /// <summary>
    /// Quanto ti interessa, da 1 a 5: la scegli tu.
    /// </summary>
    public int? Priorita { get; set; }

    /// <summary>
    /// Da avvisare se accetti un'altra offerta.
    /// </summary>
    public bool DaAvvisare { get; set; }

    public string? LinkOfferta { get; set; }

    /// <summary>
    /// Testo dell'annuncio, copiato quando ci si candida: gli annunci online spariscono.
    /// </summary>
    public string? TestoAnnuncio { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Diario: telefonate, email, colloqui, note e cambi di stato.
    /// </summary>
    public List<EventoCandidatura> Eventi { get; set; } = [];

    /// <summary>
    /// Cose da chiarire: "contratto indeterminato?", "modalità di lavoro?".
    /// </summary>
    public List<DomandaCandidatura> Domande { get; set; } = [];
}

/// <summary>
/// I valori sono salvati nel database: non cambiarli, aggiungerne di nuovi in fondo.
/// L'ordine con cui si mostrano è in <see cref="StatiCandidatura.Ordine"/>.
/// </summary>
public enum StatoCandidatura
{
    /// <summary>Inviata, in attesa di risposta.</summary>
    Inviata = 1,

    /// <summary>In contatto con l'azienda o il recruiter, prima dei colloqui (era "In valutazione").</summary>
    InContatto = 2,

    Colloquio = 3,
    Offerta = 4,

    /// <summary>Hanno detto di no.</summary>
    Rifiutata = 5,

    /// <summary>Ti sei ritirato tu.</summary>
    Ritirata = 6,

    /// <summary>Posizione chiusa o nessuna risposta.</summary>
    Chiusa = 7,

    /// <summary>Trovata, non ancora inviata.</summary>
    DaValutare = 8,

    /// <summary>Offerta accettata.</summary>
    Accettata = 9,

    /// <summary>Consulenza: ti tengono nel loro bacino e ti propongono su altre posizioni.</summary>
    NelBacino = 10
}

public enum ModalitaLavoro
{
    InSede = 1,
    Ibrido = 2,
    Remoto = 3
}

/// <summary>
/// I valori sono salvati nel database: non cambiarli, aggiungerne di nuovi in fondo.
/// </summary>
public enum TipoRapporto
{
    /// <summary>Assunzione diretta nell'azienda.</summary>
    Diretta = 1,

    /// <summary>Società di consulenza: si lavora presso un cliente finale.</summary>
    Consulenza = 2,

    /// <summary>Un headhunter cerca per conto dell'azienda, che poi assume direttamente.</summary>
    Headhunter = 3
}

public static class StatiCandidatura
{
    /// <summary>
    /// Ordine del percorso, dal primo passo alla fine.
    /// </summary>
    public static readonly StatoCandidatura[] Ordine =
    [
        StatoCandidatura.DaValutare,
        StatoCandidatura.Inviata,
        StatoCandidatura.InContatto,
        StatoCandidatura.NelBacino,
        StatoCandidatura.Colloquio,
        StatoCandidatura.Offerta,
        StatoCandidatura.Accettata,
        StatoCandidatura.Rifiutata,
        StatoCandidatura.Ritirata,
        StatoCandidatura.Chiusa
    ];

    /// <summary>
    /// La candidatura è finita: non serve più ricordarsi di lei.
    /// </summary>
    public static bool Conclusa(StatoCandidatura stato) =>
        stato is StatoCandidatura.Accettata or StatoCandidatura.Rifiutata
            or StatoCandidatura.Ritirata or StatoCandidatura.Chiusa;

    public static string Nome(StatoCandidatura stato) => stato switch
    {
        StatoCandidatura.DaValutare => "Da valutare",
        StatoCandidatura.Inviata => "Inviata",
        StatoCandidatura.InContatto => "In contatto",
        StatoCandidatura.NelBacino => "Nel bacino",
        StatoCandidatura.Colloquio => "Colloqui",
        StatoCandidatura.Offerta => "Offerta",
        StatoCandidatura.Accettata => "Accettata",
        StatoCandidatura.Rifiutata => "Rifiutata",
        StatoCandidatura.Ritirata => "Ritirata",
        StatoCandidatura.Chiusa => "Chiusa / nessuna risposta",
        _ => stato.ToString()
    };

    public static string Nome(TipoRapporto tipo) => tipo switch
    {
        TipoRapporto.Diretta => "Assunzione diretta",
        TipoRapporto.Consulenza => "Consulenza",
        TipoRapporto.Headhunter => "Tramite headhunter",
        _ => tipo.ToString()
    };
}
