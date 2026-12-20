using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public record CurrentUser(int UserId, UserRole Role, string FullName);

public interface ITicketService
{
    Task<List<TicketResponse>> GetAllAsync(TicketStatus? status, TicketPriority? priority, string? search, CurrentUser currentUser);
    Task<TicketResponse> GetByIdAsync(int id, CurrentUser currentUser);
    Task<TicketResponse> CreateAsync(CreateTicketRequest request, CurrentUser currentUser);
    Task<TicketResponse> AssignAsync(int id, AssignTicketRequest request, CurrentUser currentUser);
    Task<TicketResponse> UpdateStatusAsync(int id, UpdateTicketStatusRequest request, CurrentUser currentUser);
    Task DeleteAsync(int id);

    Task<List<CommentResponse>> GetCommentsAsync(int ticketId, CurrentUser currentUser);
    Task<CommentResponse> AddCommentAsync(int ticketId, CreateCommentRequest request, CurrentUser currentUser);
}