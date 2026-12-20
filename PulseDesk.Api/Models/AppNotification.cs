using System.ComponentModel.DataAnnotations;

namespace PulseDesk.Api.Models;

public class AppNotification
{
    public int Id { get; set; }

    public int RecipientUserId { get; set; }
    public AppUser RecipientUser { get; set; } = null!;

    public int? TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required, MaxLength(40)]
    public string Type { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}