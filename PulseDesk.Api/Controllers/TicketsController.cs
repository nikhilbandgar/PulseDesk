using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;
using PulseDesk.Api.Services;

namespace PulseDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketsController(ITicketService ticketService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TicketResponse>>> GetAll(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? search)
    {
        var tickets = await ticketService.GetAllAsync(status, priority, search, GetCurrentUser());
        return Ok(tickets);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> GetById(int id)
    {
        var ticket = await ticketService.GetByIdAsync(id, GetCurrentUser());
        return Ok(ticket);
    }

    [HttpPost]
    [Authorize(Roles = "User,Admin")]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
    {
        var created = await ticketService.CreateAsync(request, GetCurrentUser());
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/assign")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TicketResponse>> Assign(
        int id,
        [FromBody] AssignTicketRequest request)
    {
        var updated = await ticketService.AssignAsync(id, request, GetCurrentUser());
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "User,Engineer,Admin")]
    public async Task<ActionResult<TicketResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateTicketStatusRequest request)
    {
        var updated = await ticketService.UpdateStatusAsync(id, request, GetCurrentUser());
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await ticketService.DeleteAsync(id);
        return NoContent();
    }
    [HttpGet("{id:int}/comments")]
    public async Task<ActionResult<List<CommentResponse>>> GetComments(int id)
    {
        var comments = await ticketService.GetCommentsAsync(id, GetCurrentUser());
        return Ok(comments);
    }

    [HttpPost("{id:int}/comments")]
    public async Task<ActionResult<CommentResponse>> AddComment(
        int id,
        [FromBody] CreateCommentRequest request)
    {
        var created = await ticketService.AddCommentAsync(id, request, GetCurrentUser());
        return Created($"/api/tickets/{id}/comments/{created.Id}", created);
    }

    private CurrentUser GetCurrentUser()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Missing user identity claim.");

        var roleClaim = User.FindFirstValue(ClaimTypes.Role)
            ?? throw new UnauthorizedAccessException("Missing role claim.");

        var nameClaim = User.FindFirstValue(ClaimTypes.Name) ?? "User";

        return new CurrentUser(int.Parse(userIdClaim), Enum.Parse<UserRole>(roleClaim), nameClaim);
    }
}