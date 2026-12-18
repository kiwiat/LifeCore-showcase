namespace LifeCore.Features.Login.DTOs;

/// <summary>
/// Rappresenta le credenziali inviate per effettuare il login.
/// </summary>
/// <param name="Email">Email dell'utente.</param>
/// <param name="Password">Password dell'utente.</param>
public record LoginRequestDto(
    string Email,
    string Password);