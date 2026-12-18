namespace LifeCore.Domain.Entities;

/// <summary>
/// Una cosa da chiarire su una candidatura ("contratto indeterminato?"), con la risposta quando arriva.
/// </summary>
public class DomandaCandidatura
{
    public int Id { get; set; }

    public int CandidaturaId { get; set; }

    public Candidatura? Candidatura { get; set; }

    public required string Testo { get; set; }

    public bool Chiarita { get; set; }

    /// <summary>
    /// Cosa ti hanno risposto, se l'hai chiarita.
    /// </summary>
    public string? Risposta { get; set; }
}

/// <summary>
/// Le regole che segui nella ricerca di lavoro, scritte da te: una sola riga (Id = 1).
/// </summary>
public class RegoleCandidature
{
    public const int IdUnico = 1;

    public int Id { get; set; } = IdUnico;

    public string Testo { get; set; } = "";
}
