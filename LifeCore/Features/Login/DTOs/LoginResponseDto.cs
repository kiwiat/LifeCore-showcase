namespace LifeCore.Features.Login.DTOs;

/// <summary>
/// Rappresenta la risposta restituita dopo un login riuscito.
/// </summary>
/// <param name="AccessToken">Token JWT da utilizzare nelle richieste API.</param>
/// <param name="ExpiresAt">Data e ora di scadenza del token.</param>
/// <param name="TokenType">Tipo di token utilizzato.</param>
public record LoginResponseDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string TokenType = "Bearer");