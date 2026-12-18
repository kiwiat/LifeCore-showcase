namespace LifeCore.Domain.Entities;

/// <summary>
/// Una voce del diario di una candidatura: cosa è successo, quando e con chi.
/// Serve a non perdere i dettagli tra un contatto e l'altro, che possono passare settimane.
/// </summary>
public class EventoCandidatura
{
    public int Id { get; set; }

    public int CandidaturaId { get; set; }

    public Candidatura? Candidatura { get; set; }

    /// <summary>
    /// Giorno e ora dell'evento (ora locale).
    /// </summary>
    public DateTime Data { get; set; }

    public TipoEventoCandidatura Tipo { get; set; }

    /// <summary>
    /// Con chi: recruiter, HR, responsabile… (testo libero).
    /// </summary>
    public string? Persona { get; set; }

    public required string Testo { get; set; }
}

/// <summary>
/// I valori sono salvati nel database: non cambiarli, aggiungerne di nuovi in fondo.
/// </summary>
public enum TipoEventoCandidatura
{
    Nota = 1,
    Telefonata = 2,
    Email = 3,
    Messaggio = 4,
    Colloquio = 5,

    /// <summary>Registrato da solo quando cambia lo stato della candidatura.</summary>
    CambioStato = 6
}
