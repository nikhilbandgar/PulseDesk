using Microsoft.EntityFrameworkCore;
using PulseDesk.Api.Data;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public class UserService(AppDbContext context) : IUserService
{
    public async Task<List<UserSummary>> GetAllAsync(UserRole? role, string? search)
    {
        IQueryable<AppUser> query = context.Users.AsNoTracking();

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.EmployeeCode.Contains(term) ||
                u.FullName.Contains(term) ||
                u.Email.Contains(term));
        }

        return await query
            .OrderBy(u => u.Role)
            .ThenBy(u => u.EmployeeCode)
            .Select(u => new UserSummary(
                u.Id, u.EmployeeCode, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAtUtc))
            .ToListAsync();
    }

    public async Task<UserSummary> CreateAsync(CreateUserRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await context.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("An account with this email already exists.");

        var employeeCode = await EmployeeCodeHelper.ResolveOrGenerateAsync(
            context, request.EmployeeCode, request.Role);

        var user = new AppUser
        {
            EmployeeCode = employeeCode,
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHelper.Hash(request.Password),
            Role = request.Role,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return MapToSummary(user);
    }

    public async Task<UserSummary> UpdateRoleAsync(
        int targetUserId,
        UpdateUserRoleRequest request,
        int currentAdminId)
    {
        if (targetUserId == currentAdminId && request.Role != UserRole.Admin)
            throw new InvalidOperationException("You cannot remove your own Admin role.");

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == targetUserId)
            ?? throw new KeyNotFoundException($"User with ID {targetUserId} was not found.");

        user.Role = request.Role;
        await context.SaveChangesAsync();

        return MapToSummary(user);
    }

    public async Task<UserSummary> UpdateStatusAsync(
        int targetUserId,
        UpdateUserStatusRequest request,
        int currentAdminId)
    {
        if (targetUserId == currentAdminId && !request.IsActive)
            throw new InvalidOperationException("You cannot deactivate your own account.");

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == targetUserId)
            ?? throw new KeyNotFoundException($"User with ID {targetUserId} was not found.");

        user.IsActive = request.IsActive;
        await context.SaveChangesAsync();

        return MapToSummary(user);
    }

    private static UserSummary MapToSummary(AppUser u) => new(
        u.Id, u.EmployeeCode, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAtUtc);
}