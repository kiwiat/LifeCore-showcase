namespace LifeCore.Features.Users.DTOs;

/// <summary>
/// Rappresenta i dati necessari per cambiare la propria password.
/// </summary>
/// <param name="CurrentPassword">Password attuale dell'utente.</param>
/// <param name="NewPassword">Nuova password desiderata.</param>
public record ChangePasswordRequestDto(
    string CurrentPassword,
    string NewPassword);