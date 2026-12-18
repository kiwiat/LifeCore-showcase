namespace LifeCore.Features.Users.DTOs;

/// <summary>
/// Rappresenta i dati necessari per creare un nuovo utente.
/// </summary>
/// <param name="Email">Indirizzo email dell'utente.</param>
/// <param name="Password">Password iniziale dell'utente.</param>
public record CreateUserRequestDto(
    string Email,
    string Password);