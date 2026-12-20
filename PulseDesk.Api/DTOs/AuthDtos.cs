using System.ComponentModel.DataAnnotations;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.DTOs;

public record LoginRequest(
    [Required] string Identifier,
    [Required] string Password
);

public record RegisterRequest(
    [Required, StringLength(80, MinimumLength = 2)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 6)] string Password,
    [StringLength(30)] string? EmployeeCode = null
);

public record UserSummary(
    int Id,
    string EmployeeCode,
    string FullName,
    string Email,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAtUtc
);

public record AuthResponse(
    string Token,
    UserSummary User
);