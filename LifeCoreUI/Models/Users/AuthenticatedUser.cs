namespace LifeCoreUI.Models.Users;

/// <summary>
/// Rappresenta l'utente autenticato nell'interfaccia.
/// </summary>
public record AuthenticatedUser(
    string UserId,
    string Email,
    IReadOnlyList<string> Roles)
{
    public bool IsAdmin =>
        Roles.Contains("Admin");

    public bool IsOspite =>
        Roles.Contains("Ospite");
}