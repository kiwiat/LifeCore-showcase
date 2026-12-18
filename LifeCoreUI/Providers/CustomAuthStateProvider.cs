using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LifeCoreUI.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace LifeCoreUI.Providers;

public class CustomAuthStateProvider(
    TokenService tokenService)
    : AuthenticationStateProvider
{
    private ClaimsPrincipal _currentUser =
        new(new ClaimsIdentity());

    public override Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        return Task.FromResult(
            new AuthenticationState(_currentUser));
    }

    public async Task RestoreAuthenticationAsync()
    {
        await tokenService.RestoreAsync();

        var token = tokenService.GetValidToken();

        if (string.IsNullOrWhiteSpace(token))
        {
            SetAnonymousUser();
            return;
        }

        var handler = new JwtSecurityTokenHandler();

        if (!handler.CanReadToken(token))
        {
            await tokenService.ClearAsync();
            SetAnonymousUser();
            return;
        }

        var jwt = handler.ReadJwtToken(token);
        var claims = jwt.Claims.ToList();

        // Normalizza il claim dei ruoli per ASP.NET Core.
        foreach (var claim in claims
            .Where(c => c.Type is "role" or "roles")
            .ToList())
        {
            claims.Add(
                new Claim(ClaimTypes.Role, claim.Value));
        }

        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "LifeCore",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);

        _currentUser = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }

    public void SetAuthenticatedUser(
        CurrentUserDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Email)
        };

        claims.AddRange(
            user.Roles.Select(
                role => new Claim(ClaimTypes.Role, role)));

        _currentUser = new ClaimsPrincipal(
            new ClaimsIdentity(claims, "LifeCore"));

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }

    public async Task ClearAuthenticationAsync()
    {
        SetAnonymousUser();
        await tokenService.ClearAsync();
    }

    private void SetAnonymousUser()
    {
        _currentUser = new ClaimsPrincipal(
            new ClaimsIdentity());

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }
}