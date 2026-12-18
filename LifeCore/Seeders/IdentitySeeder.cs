using LifeCore.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace LifeCore.Seeders;

/// <summary>
/// Inizializza i ruoli e l'utente amministratore.
/// </summary>
public class IdentitySeeder(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration)
{
    private static readonly string[] Roles = ["Admin", "Ospite"];

    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedAdminAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole(role));

            EnsureSucceeded(result);
        }
    }

    private async Task SeedAdminAsync()
    {
        var email = configuration["Identity:AdminEmail"];
        var password = configuration["Identity:AdminPassword"];
        
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Le credenziali iniziali dell'Admin non sono configurate.");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                admin,
                password);

            EnsureSucceeded(createResult);
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin,
                "Admin");

            EnsureSucceeded(roleResult);
        }
    }

    private static void EnsureSucceeded(
        IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(e => $"{e.Code}: {e.Description}"));

        throw new InvalidOperationException(
            $"Errore durante il seeding di Identity: {errors}");
    }
}