namespace LifeCore.Features.Users.DTOs;

/// <summary>
/// Rappresenta i dati pubblici di un utente.
/// </summary>
public record UserDto(
    string Id,
    string? UserName,
    string? Email,
    bool EmailConfirmed,
    IList<string> Roles);