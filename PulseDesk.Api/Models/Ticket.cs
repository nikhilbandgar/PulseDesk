using System.ComponentModel.DataAnnotations;

namespace PulseDesk.Api.Models;

public enum TicketPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum TicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}

public class Ticket
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string TicketNumber { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    // Ownership & Assignment foreign keys
    public int CreatedByUserId { get; set; }
    public AppUser CreatedByUser { get; set; } = null!;

    public int? AssignedToUserId { get; set; }
    public AppUser? AssignedToUser { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime SlaDueAtUtc { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
    public ICollection<TicketComment> Comments { get; set; } = [];
    public DateTime? SlaWarningSentAtUtc { get; set; }

    public DateTime? SlaBreachNotifiedAtUtc { get; set; }
}