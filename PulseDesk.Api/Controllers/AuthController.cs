using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Services;

namespace PulseDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        return Ok(result);
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request);
        return Ok(result);
    }

    [HttpGet("engineers")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<UserSummary>>> GetEngineers()
    {
        var engineers = await authService.GetEngineersAsync();
        return Ok(engineers);
    }
}