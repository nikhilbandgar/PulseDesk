using System.ComponentModel.DataAnnotations;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.DTOs;

public record CreateTicketRequest(
    [Required, StringLength(120, MinimumLength = 5)] string Title,
    [Required, StringLength(1000, MinimumLength = 10)] string Description,
    TicketPriority Priority
);

public record AssignTicketRequest(
    [Range(1, int.MaxValue)] int EngineerId,
    [Required] string RowVersion
);

public record UpdateTicketStatusRequest(
    TicketStatus NewStatus,
    [Required] string RowVersion
);

public record TicketResponse(
    int Id,
    string TicketNumber,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    int CreatedByUserId,
    string CreatedByName,
    int? AssignedToUserId,
    string? AssignedToName,
    DateTime CreatedAtUtc,
    DateTime SlaDueAtUtc,
    DateTime? ResolvedAtUtc,
    bool IsSlaBreached,
    string RowVersion,
    int CommentCount
);

public record CreateCommentRequest(
    [Required, StringLength(1500, MinimumLength = 1)] string Message,
    bool IsInternalNote = false
);

public record CommentResponse(
    int Id,
    int TicketId,
    int AuthorUserId,
    string AuthorName,
    UserRole AuthorRole,
    string Message,
    bool IsInternalNote,
    DateTime CreatedAtUtc
);