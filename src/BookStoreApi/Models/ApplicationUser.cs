using Microsoft.AspNetCore.Identity;

namespace BookStoreApi.Models;

/// <summary>
/// Extends ASP.NET Core Identity's built-in user with the extra profile
/// field the store needs. Identity already handles password hashing,
/// email uniqueness, and lockout — we don't reinvent any of that.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
