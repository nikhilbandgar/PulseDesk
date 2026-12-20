using System.ComponentModel.DataAnnotations;

namespace PulseDesk.Api.Models;

public class TicketComment
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    public int AuthorUserId { get; set; }
    public AppUser AuthorUser { get; set; } = null!;

    [Required, MaxLength(1500)]
    public string Message { get; set; } = string.Empty;

    // Only Admins and Engineers can create or view internal notes
    public bool IsInternalNote { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}