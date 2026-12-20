namespace PulseDesk.Api.DTOs;

public record NotificationResponse(
    int Id,
    int? TicketId,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAtUtc
);