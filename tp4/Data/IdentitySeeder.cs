using Microsoft.AspNetCore.Identity;
using tp4.Models;

namespace tp4.Data;

public static class IdentitySeeder
{
    private static readonly string[] Roles = ["Admin", "Customer"];

    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in Roles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Impossible de créer le rôle {roleName}: " +
                    string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }

        var adminEmail = configuration["AdminSeed:Email"]
            ?? throw new InvalidOperationException("La configuration AdminSeed:Email est absente.");

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            var adminPassword = configuration["AdminSeed:Password"];
            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                throw new InvalidOperationException(
                    "Mot de passe Admin absent. Configurez-le avec " +
                    "dotnet user-secrets set \"AdminSeed:Password\" \"<mot-de-passe>\".");
            }

            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                City = "Administration"
            };

            var userResult = await userManager.CreateAsync(admin, adminPassword);
            if (!userResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Impossible de créer le compte Admin: " +
                    string.Join("; ", userResult.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Impossible d'affecter le rôle Admin: " +
                    string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }
    }
}
