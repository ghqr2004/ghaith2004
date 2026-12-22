using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CyberPortal.Infrastructure.Security;

public static class SuperAdminSeeder
{
    public static async Task SeedSuperAdminAsync(
        AppDbContext db,
        IConfiguration configuration,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken ct = default)
    {
        var email = configuration["Seed:SuperAdminEmail"]?.Trim().ToLowerInvariant();
        var password = configuration["Seed:SuperAdminPassword"];
        var rawUsername = configuration["Seed:SuperAdminUsername"] ?? "@owner";
        var username = "@" + rawUsername.Trim().ToLowerInvariant().TrimStart('@');

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("SuperAdmin seeder skipped (Seed:SuperAdminEmail / Seed:SuperAdminPassword not set in user-secrets/env).");
            return;
        }

        if (await db.Users.AnyAsync(u => u.Email == email || u.Username == username, ct))
        {
            return;
        }

        var superAdminRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.SuperAdmin, ct);
        if (superAdminRole is null) return;

        var owner = new User
        {
            FullName = configuration["Seed:SuperAdminName"] ?? "Site Owner",
            Username = username,
            Email = email,
            PasswordHash = passwordHasher.Hash(password),
            PreferredLang = "ar",
            IsEmailVerified = true,
            IsActive = true
        };
        owner.UserRoles.Add(new UserRole { RoleId = superAdminRole.Id });

        db.Users.Add(owner);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("SuperAdmin account {Username} seeded securely.", username);
    }
}
