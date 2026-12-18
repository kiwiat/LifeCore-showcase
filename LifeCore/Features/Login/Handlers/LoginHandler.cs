using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LifeCore.Domain.Entities;
using LifeCore.Features.Login.DTOs;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace LifeCore.Features.Login.Handlers;

/// <summary>
/// Richiede l'autenticazione di un utente.
/// </summary>
/// <param name="Email">Email dell'utente.</param>
/// <param name="Password">Password dell'utente.</param>
public record LoginCommand(
    string Email,
    string Password) : IRequest<LoginResponseDto>;

/// <summary>
/// Gestisce l'autenticazione e la generazione del token JWT.
/// </summary>
public class LoginHandler(
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration)
    : IRequestHandler<LoginCommand, LoginResponseDto>
{
    private static readonly TimeSpan TokenLifetime =
        TimeSpan.FromMinutes(15);

    /// <summary>
    /// Verifica le credenziali e genera un token JWT.
    /// </summary>
    public async Task<LoginResponseDto> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        // Stesso messaggio per email inesistente, password errata e account bloccato:
        // chi prova non deve capire quale dei tre casi ha incontrato.
        if (user is null)
            throw CredenzialiNonValide();

        if (await userManager.IsLockedOutAsync(user))
            throw CredenzialiNonValide();

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            // Conta il tentativo fallito: oltre la soglia l'account resta bloccato per un po'.
            await userManager.AccessFailedAsync(user);
            throw CredenzialiNonValide();
        }

        if (await userManager.GetAccessFailedCountAsync(user) > 0)
            await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(ClaimTypes.Name, user.UserName ?? user.Email!)
        };

        claims.AddRange(
            roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "La configurazione Jwt:Key non è presente.");

        var issuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException(
                "La configurazione Jwt:Issuer non è presente.");

        var audience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException(
                "La configurazione Jwt:Audience non è presente.");

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTimeOffset.UtcNow.Add(TokenLifetime);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return new LoginResponseDto(
            accessToken,
            expiresAt);
    }

    private static UnauthorizedAccessException CredenzialiNonValide() =>
        new("Email o password non valide.");
}