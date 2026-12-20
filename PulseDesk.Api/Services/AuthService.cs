using System.IdentityModel.Tokens.Jwt;
using System.Security.Authentication;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PulseDesk.Api.Data;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public class AuthService(AppDbContext context, IConfiguration config) : IAuthService
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var raw = request.Identifier.Trim();
        var emailLookup = raw.ToLowerInvariant();
        var codeLookup = raw.ToUpperInvariant();

        var user = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailLookup || u.EmployeeCode == codeLookup);

        if (user is null || !PasswordHelper.Verify(request.Password, user.PasswordHash))
            throw new AuthenticationException("Invalid email/user ID or password.");

        if (!user.IsActive)
            throw new AuthenticationException("This account has been deactivated. Contact an administrator.");

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await context.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("An account with this email already exists.");

        var employeeCode = await EmployeeCodeHelper.ResolveOrGenerateAsync(
            context, request.EmployeeCode, UserRole.User);

        // Public self-registration always creates a standard User (prevents privilege escalation)
        var user = new AppUser
        {
            EmployeeCode = employeeCode,
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHelper.Hash(request.Password),
            Role = UserRole.User,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return BuildAuthResponse(user);
    }

    public async Task<List<UserSummary>> GetEngineersAsync()
    {
        return await context.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Engineer && u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new UserSummary(
                u.Id, u.EmployeeCode, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAtUtc))
            .ToListAsync();
    }

    private AuthResponse BuildAuthResponse(AppUser user)
    {
        var jwtKey = config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is missing.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("employee_code", user.EmployeeCode),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var expiryMinutes = int.TryParse(config["Jwt:ExpiryMinutes"], out var mins) ? mins : 120;

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            new UserSummary(
                user.Id, user.EmployeeCode, user.FullName, user.Email, user.Role, user.IsActive, user.CreatedAtUtc)
        );
    }
}