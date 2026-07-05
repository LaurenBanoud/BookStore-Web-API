using BookStoreApi.Models;
using Microsoft.AspNetCore.Identity;

namespace BookStoreApi.Data;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}

/// <summary>
/// Makes sure the two roles the app relies on always exist. This is the
/// only "seeding" done automatically — no default admin account is
/// created, on purpose (see README for how to create the first admin).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { RoleNames.Admin, RoleNames.Customer })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}
