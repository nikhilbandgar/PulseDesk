using System.ComponentModel.DataAnnotations;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.DTOs;

public record CreateUserRequest(
    [StringLength(30)] string? EmployeeCode,
    [Required, StringLength(80, MinimumLength = 2)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 6)] string Password,
    UserRole Role
);

public record UpdateUserRoleRequest(UserRole Role);

public record UpdateUserStatusRequest(bool IsActive);