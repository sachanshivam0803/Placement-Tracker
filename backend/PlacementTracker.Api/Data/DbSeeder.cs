using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Data;

public static class DbSeeder
{
    // Creates one admin account on first run so the team can log in as the
    // placement officer. Students register themselves through the API.
    public static async Task SeedAdminAsync(
        AppDbContext db,
        IPasswordHasher<User> hasher,
        string email,
        string fullName,
        string? password)
    {
        var adminExists = await db.Users.AnyAsync(u => u.Role == UserRole.Admin);
        if (adminExists)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "No admin account exists. Set SeedAdmin:Password " +
                "(environment variable SeedAdmin__Password) so the first admin can be created.");
        }

        var admin = new User
        {
            FullName = fullName,
            Email = email.Trim().ToLower(),
            Role = UserRole.Admin
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
