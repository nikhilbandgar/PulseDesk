using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public interface IUserService
{
    Task<List<UserSummary>> GetAllAsync(UserRole? role, string? search);
    Task<UserSummary> CreateAsync(CreateUserRequest request);
    Task<UserSummary> UpdateRoleAsync(int targetUserId, UpdateUserRoleRequest request, int currentAdminId);
    Task<UserSummary> UpdateStatusAsync(int targetUserId, UpdateUserStatusRequest request, int currentAdminId);
}