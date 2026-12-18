using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Users.DTOs;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Features.Users.Queries;

/// <summary>
/// Richiede il recupero degli utenti con filtri e ordinamento.
/// </summary>
/// <param name="Ruolo">Filtra per ruolo, ad esempio Admin o Ospite.</param>
/// <param name="Ricerca">Cerca nell'email o nello username.</param>
/// <param name="EmailConfermata">Filtra per conferma dell'email.</param>
/// <param name="OrdinaPer">Campo utilizzato per l'ordinamento.</param>
/// <param name="Direzione">Direzione dell'ordinamento.</param>
public record GetUsersQuery(
    string? Ruolo = null,
    string? Ricerca = null,
    bool? EmailConfermata = null,
    OrdinaUtentiPer OrdinaPer = OrdinaUtentiPer.Email,
    DirezioneOrdinamento Direzione = DirezioneOrdinamento.Asc)
    : IRequest<List<UserDto>>;

public enum OrdinaUtentiPer
{
    Email,
    UserName
}

public enum DirezioneOrdinamento
{
    Asc,
    Desc
}

/// <summary>
/// Recupera gli utenti applicando filtri e ordinamento.
/// </summary>
public class GetUsersHandler(
    AppDbContext db,
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<GetUsersQuery, List<UserDto>>
{
    public async Task<List<UserDto>> Handle(
        GetUsersQuery request,
        CancellationToken ct)
    {
        IQueryable<ApplicationUser> users = userManager.Users
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Ricerca))
        {
            var ricerca = request.Ricerca.Trim();

            users = users.Where(user =>
                (user.Email != null && user.Email.Contains(ricerca)) ||
                (user.UserName != null && user.UserName.Contains(ricerca)));
        }

        if (request.EmailConfermata.HasValue)
        {
            users = users.Where(
                user => user.EmailConfirmed == request.EmailConfermata.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Ruolo))
        {
            var ruolo = request.Ruolo.Trim();

            users = users.Where(user =>
                db.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id &&
                    db.Roles.Any(role =>
                        role.Id == userRole.RoleId &&
                        role.Name == ruolo)));
        }

        users = (request.OrdinaPer, request.Direzione) switch
        {
            (OrdinaUtentiPer.Email, DirezioneOrdinamento.Asc) =>
                users.OrderBy(user => user.Email),

            (OrdinaUtentiPer.Email, DirezioneOrdinamento.Desc) =>
                users.OrderByDescending(user => user.Email),

            (OrdinaUtentiPer.UserName, DirezioneOrdinamento.Asc) =>
                users.OrderBy(user => user.UserName),

            (OrdinaUtentiPer.UserName, DirezioneOrdinamento.Desc) =>
                users.OrderByDescending(user => user.UserName),

            _ => users.OrderBy(user => user.Email)
        };

        var userList = await users.ToListAsync(ct);
        var result = new List<UserDto>(userList.Count);

        foreach (var user in userList)
        {
            ct.ThrowIfCancellationRequested();

            var roles = await userManager.GetRolesAsync(user);

            result.Add(new UserDto(
                user.Id,
                user.UserName,
                user.Email,
                user.EmailConfirmed,
                roles));
        }

        return result;
    }
}