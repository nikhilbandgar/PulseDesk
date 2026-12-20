using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PulseDesk.Api.Data;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public static partial class EmployeeCodeHelper
{
    [GeneratedRegex("^[A-Z0-9_-]{3,30}$")]
    private static partial Regex CodeFormatRegex();

    public static string NormalizeAndValidate(string rawCode)
    {
        var normalized = rawCode.Trim().ToUpperInvariant();
        if (!CodeFormatRegex().IsMatch(normalized))
        {
            throw new InvalidOperationException(
                "Custom User ID must be 3-30 characters using only letters, numbers, hyphens, or underscores.");
        }

        return normalized;
    }

    public static async Task<string> ResolveOrGenerateAsync(
        AppDbContext context,
        string? requestedCode,
        UserRole role)
    {
        if (!string.IsNullOrWhiteSpace(requestedCode))
        {
            var code = NormalizeAndValidate(requestedCode);
            var exists = await context.Users.AnyAsync(u => u.EmployeeCode == code);
            if (exists)
                throw new InvalidOperationException($"User ID '{code}' is already in use.");

            return code;
        }

        var prefix = role switch
        {
            UserRole.Admin => "ADM",
            UserRole.Engineer => "ENG",
            _ => "USR"
        };

        var nextNumber = await context.Users.CountAsync(u => u.Role == role) + 1;
        while (true)
        {
            var candidate = $"{prefix}-{nextNumber:D3}";
            if (!await context.Users.AnyAsync(u => u.EmployeeCode == candidate))
                return candidate;

            nextNumber++;
        }
    }
}