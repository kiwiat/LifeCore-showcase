namespace LifeCoreUI.Models.Users;

/// <summary>
/// Rappresenta i dati di un utente visualizzati nell'interfaccia.
/// </summary>
/// <param name="Id">Identificativo dell'utente.</param>
/// <param name="UserName">Nome utente.</param>
/// <param name="Email">Indirizzo email.</param>
/// <param name="EmailConfirmed">Indica se l'email è confermata.</param>
/// <param name="Roles">Ruoli assegnati all'utente.</param>
public record UserDto(
    string Id,
    string? UserName,
    string? Email,
    bool EmailConfirmed,
    IList<string> Roles);