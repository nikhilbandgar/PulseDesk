using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;
using PulseDesk.Api.Services;

namespace PulseDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserSummary>>> GetAll(
        [FromQuery] UserRole? role,
        [FromQuery] string? search)
    {
        var users = await userService.GetAllAsync(role, search);
        return Ok(users);
    }

    [HttpPost]
    public async Task<ActionResult<UserSummary>> Create([FromBody] CreateUserRequest request)
    {
        var created = await userService.CreateAsync(request);
        return Created($"/api/users/{created.Id}", created);
    }

    [HttpPatch("{id:int}/role")]
    public async Task<ActionResult<UserSummary>> UpdateRole(
        int id,
        [FromBody] UpdateUserRoleRequest request)
    {
        var updated = await userService.UpdateRoleAsync(id, request, GetCurrentAdminId());
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<UserSummary>> UpdateStatus(
        int id,
        [FromBody] UpdateUserStatusRequest request)
    {
        var updated = await userService.UpdateStatusAsync(id, request, GetCurrentAdminId());
        return Ok(updated);
    }

    private int GetCurrentAdminId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Missing user identity claim.");
        return int.Parse(claim);
    }
}