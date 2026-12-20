using Microsoft.EntityFrameworkCore;
using PulseDesk.Api.Models;
using PulseDesk.Api.Services;

namespace PulseDesk.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context, IConfiguration config)
    {
        if (await context.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var email = config["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["BootstrapAdmin:Password"];
        var fullName = config["BootstrapAdmin:FullName"]?.Trim() ?? "System Admin";
        var code = config["BootstrapAdmin:EmployeeCode"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return; // Override via environment variables or User Secrets when deploying

        var resolvedCode = await EmployeeCodeHelper.ResolveOrGenerateAsync(context, code, UserRole.Admin);

        context.Users.Add(new AppUser
        {
            EmployeeCode = resolvedCode,
            FullName = fullName,
            Email = email,
            PasswordHash = PasswordHelper.Hash(password),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
    }
}