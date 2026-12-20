using Microsoft.EntityFrameworkCore;
using PulseDesk.Api.Data;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public class TicketService(
    AppDbContext context,
    INotificationService notificationService) : ITicketService
{
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress],
        [TicketStatus.InProgress] = [TicketStatus.Resolved, TicketStatus.Open],
        [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.InProgress],
        [TicketStatus.Closed] = []
    };

    public async Task<List<TicketResponse>> GetAllAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? search,
        CurrentUser currentUser)
    {
        IQueryable<Ticket> query = context.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser);

        query = currentUser.Role switch
        {
            UserRole.User => query.Where(t => t.CreatedByUserId == currentUser.UserId),
            UserRole.Engineer => query.Where(t => t.AssignedToUserId == currentUser.UserId),
            _ => query
        };

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.Title.Contains(term) ||
                t.TicketNumber.Contains(term) ||
                t.CreatedByUser.FullName.Contains(term) ||
                (t.AssignedToUser != null && t.AssignedToUser.FullName.Contains(term)));
        }

        var tickets = await query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.SlaDueAtUtc)
            .ToListAsync();

        var ticketIds = tickets.Select(t => t.Id).ToList();
        var countsQuery = context.TicketComments
            .AsNoTracking()
            .Where(c => ticketIds.Contains(c.TicketId));

        if (currentUser.Role == UserRole.User)
            countsQuery = countsQuery.Where(c => !c.IsInternalNote);

        var commentCounts = await countsQuery
            .GroupBy(c => c.TicketId)
            .Select(g => new { TicketId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TicketId, x => x.Count);

        return tickets
            .Select(t => MapToResponse(t, commentCounts.GetValueOrDefault(t.Id, 0)))
            .ToList();
    }

    public async Task<TicketResponse> GetByIdAsync(int id, CurrentUser currentUser)
    {
        var ticket = await context.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Ticket with ID {id} was not found.");

        EnsureCanView(ticket, currentUser);

        var count = await CountVisibleCommentsAsync(id, currentUser.Role);
        return MapToResponse(ticket, count);
    }

    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request, CurrentUser currentUser)
    {
        var creator = await context.Users.FindAsync(currentUser.UserId)
            ?? throw new KeyNotFoundException("Authenticated user not found.");

        var now = DateTime.UtcNow;

        var ticket = new Ticket
        {
            TicketNumber = $"INC-{now:yyyy}-{Random.Shared.Next(1000, 9999)}",
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CreatedByUserId = creator.Id,
            CreatedByUser = creator,
            CreatedAtUtc = now,
            SlaDueAtUtc = CalculateSlaDueDate(now, request.Priority)
        };

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        // Notify Admins when a new incident is logged
        var adminIds = await GetAdminUserIdsAsync();
        var recipients = adminIds.Where(id => id != currentUser.UserId);
        await notificationService.NotifyUsersAsync(
            recipients,
            ticket.Id,
            "TicketCreated",
            $"New {ticket.Priority} Ticket: {ticket.TicketNumber}",
            $"{creator.FullName} raised \"{ticket.Title}\".");

        return MapToResponse(ticket, 0);
    }

    public async Task<TicketResponse> AssignAsync(int id, AssignTicketRequest request, CurrentUser currentUser)
    {
        var ticket = await context.Tickets
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Ticket with ID {id} was not found.");

        if (ticket.Status == TicketStatus.Closed)
            throw new InvalidOperationException("Closed tickets cannot be reassigned.");

        var clientRowVersion = ParseAndVerifyRowVersion(ticket, request.RowVersion);

        
        var engineer = await context.Users
            .FirstOrDefaultAsync(u =>
                u.Id == request.EngineerId &&
                u.Role == UserRole.Engineer &&
                u.IsActive)
            ?? throw new InvalidOperationException("Selected assignee is not an active Engineer.");

        context.Entry(ticket).Property(t => t.RowVersion).OriginalValue = clientRowVersion;

        ticket.AssignedToUserId = engineer.Id;
        ticket.AssignedToUser = engineer;

        await context.SaveChangesAsync();

        // Notify the assigned Engineer and the ticket Creator
        var recipients = new[] { engineer.Id, ticket.CreatedByUserId }
            .Where(uid => uid != currentUser.UserId);

        await notificationService.NotifyUsersAsync(
            recipients,
            ticket.Id,
            "TicketAssigned",
            $"Assigned: {ticket.TicketNumber}",
            $"{currentUser.FullName} assigned \"{ticket.Title}\" to {engineer.FullName}.");

        var count = await CountVisibleCommentsAsync(id, UserRole.Admin);
        return MapToResponse(ticket, count);
    }

    public async Task<TicketResponse> UpdateStatusAsync(
        int id,
        UpdateTicketStatusRequest request,
        CurrentUser currentUser)
    {
        var ticket = await context.Tickets
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Ticket with ID {id} was not found.");

        var clientRowVersion = ParseAndVerifyRowVersion(ticket, request.RowVersion);

        if (ticket.Status == request.NewStatus ||
            !AllowedTransitions[ticket.Status].Contains(request.NewStatus))
        {
            throw new InvalidOperationException(
                $"Invalid workflow transition from '{ticket.Status}' to '{request.NewStatus}'.");
        }

        if (request.NewStatus == TicketStatus.InProgress && !ticket.AssignedToUserId.HasValue)
        {
            throw new InvalidOperationException(
                "An Admin must assign an Engineer before work can begin on this ticket.");
        }

        ValidateRolePermissionForTransition(ticket, request.NewStatus, currentUser);

        var previousStatus = ticket.Status;
        context.Entry(ticket).Property(t => t.RowVersion).OriginalValue = clientRowVersion;

        ticket.Status = request.NewStatus;
        ticket.ResolvedAtUtc = request.NewStatus switch
        {
            TicketStatus.Resolved => DateTime.UtcNow,
            TicketStatus.InProgress => null,
            _ => ticket.ResolvedAtUtc
        };

        await context.SaveChangesAsync();

        var isReopened = previousStatus == TicketStatus.Resolved &&
                         request.NewStatus == TicketStatus.InProgress;

        var (notifType, notifTitle, actionText) = (isReopened, request.NewStatus) switch
        {
            (true, _) => ("TicketReopened", $"Reopened: {ticket.TicketNumber}", "reopened"),
            (_, TicketStatus.Closed) => ("TicketClosed", $"Closed: {ticket.TicketNumber}", "closed"),
            (_, TicketStatus.Resolved) => ("TicketResolved", $"Resolved: {ticket.TicketNumber}", "marked as Resolved"),
            (_, TicketStatus.InProgress) => ("StatusChanged", $"In Progress: {ticket.TicketNumber}", "started work on"),
            _ => ("StatusChanged", $"Updated: {ticket.TicketNumber}", $"moved to {request.NewStatus}")
        };

        var adminIds = await GetAdminUserIdsAsync();
        var recipients = new List<int>(adminIds) { ticket.CreatedByUserId };
        if (ticket.AssignedToUserId.HasValue)
            recipients.Add(ticket.AssignedToUserId.Value);

        await notificationService.NotifyUsersAsync(
            recipients.Where(uid => uid != currentUser.UserId),
            ticket.Id,
            notifType,
            notifTitle,
            $"{currentUser.FullName} {actionText} \"{ticket.Title}\".");

        var count = await CountVisibleCommentsAsync(id, currentUser.Role);
        return MapToResponse(ticket, count);
    }

    public async Task DeleteAsync(int id)
    {
        var ticket = await context.Tickets.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Ticket with ID {id} was not found.");

        context.Tickets.Remove(ticket);
        await context.SaveChangesAsync();
    }

    public async Task<List<CommentResponse>> GetCommentsAsync(int ticketId, CurrentUser currentUser)
    {
        var ticket = await context.Tickets.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new KeyNotFoundException($"Ticket with ID {ticketId} was not found.");

        EnsureCanView(ticket, currentUser);

        IQueryable<TicketComment> query = context.TicketComments
            .AsNoTracking()
            .Include(c => c.AuthorUser)
            .Where(c => c.TicketId == ticketId);

        if (currentUser.Role == UserRole.User)
            query = query.Where(c => !c.IsInternalNote);

        return await query
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new CommentResponse(
                c.Id,
                c.TicketId,
                c.AuthorUserId,
                c.AuthorUser.FullName,
                c.AuthorUser.Role,
                c.Message,
                c.IsInternalNote,
                c.CreatedAtUtc
            ))
            .ToListAsync();
    }

    public async Task<CommentResponse> AddCommentAsync(
        int ticketId,
        CreateCommentRequest request,
        CurrentUser currentUser)
    {
        var ticket = await context.Tickets.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new KeyNotFoundException($"Ticket with ID {ticketId} was not found.");

        EnsureCanView(ticket, currentUser);

        if (ticket.Status == TicketStatus.Closed)
            throw new InvalidOperationException("Cannot send messages on a Closed ticket.");

        var trimmedMessage = request.Message.Trim();
        if (string.IsNullOrEmpty(trimmedMessage))
            throw new InvalidOperationException("Message cannot be empty.");

        if (request.IsInternalNote && currentUser.Role == UserRole.User)
            throw new UnauthorizedAccessException("Users cannot post internal notes.");

        var author = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == currentUser.UserId)
            ?? throw new KeyNotFoundException("Authenticated user not found.");

        var comment = new TicketComment
        {
            TicketId = ticketId,
            AuthorUserId = author.Id,
            Message = trimmedMessage,
            IsInternalNote = request.IsInternalNote,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.TicketComments.Add(comment);
        await context.SaveChangesAsync();

        // Build notification recipients (never leak Internal Notes to standard Users)
        var adminIds = await GetAdminUserIdsAsync();
        var recipients = new List<int>(adminIds);
        if (ticket.AssignedToUserId.HasValue)
            recipients.Add(ticket.AssignedToUserId.Value);
        if (!request.IsInternalNote)
            recipients.Add(ticket.CreatedByUserId);

        var preview = trimmedMessage.Length > 90
            ? $"{trimmedMessage[..90]}..."
            : trimmedMessage;

        await notificationService.NotifyUsersAsync(
            recipients.Where(uid => uid != currentUser.UserId),
            ticket.Id,
            request.IsInternalNote ? "InternalNote" : "TicketReply",
            request.IsInternalNote
                ? $"Internal Note on {ticket.TicketNumber}"
                : $"New Reply on {ticket.TicketNumber}",
            $"{author.FullName}: {preview}");

        return new CommentResponse(
            comment.Id,
            comment.TicketId,
            author.Id,
            author.FullName,
            author.Role,
            comment.Message,
            comment.IsInternalNote,
            comment.CreatedAtUtc
        );
    }

    private Task<List<int>> GetAdminUserIdsAsync() =>
        context.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Admin)
            .Select(u => u.Id)
            .ToListAsync();

    private Task<int> CountVisibleCommentsAsync(int ticketId, UserRole role)
    {
        var query = context.TicketComments.AsNoTracking().Where(c => c.TicketId == ticketId);
        if (role == UserRole.User)
            query = query.Where(c => !c.IsInternalNote);
        return query.CountAsync();
    }

    private static void EnsureCanView(Ticket ticket, CurrentUser user)
    {
        if (user.Role == UserRole.Admin) return;

        if (user.Role == UserRole.User && ticket.CreatedByUserId != user.UserId)
            throw new UnauthorizedAccessException("You can only access tickets that you created.");

        if (user.Role == UserRole.Engineer && ticket.AssignedToUserId != user.UserId)
            throw new UnauthorizedAccessException("You can only access tickets assigned to you.");
    }

    private static void ValidateRolePermissionForTransition(
        Ticket ticket,
        TicketStatus newStatus,
        CurrentUser user)
    {
        if (user.Role == UserRole.Admin) return;

        if (user.Role == UserRole.Engineer)
        {
            if (ticket.AssignedToUserId != user.UserId)
                throw new UnauthorizedAccessException("You can only update tickets assigned to you.");

            var engineerAllowed =
                (ticket.Status == TicketStatus.Open && newStatus == TicketStatus.InProgress) ||
                (ticket.Status == TicketStatus.InProgress && newStatus == TicketStatus.Resolved);

            if (!engineerAllowed)
                throw new UnauthorizedAccessException("Engineers can only start work or mark assigned tickets as Resolved.");

            return;
        }

        if (user.Role == UserRole.User)
        {
            if (ticket.CreatedByUserId != user.UserId)
                throw new UnauthorizedAccessException("You can only update your own tickets.");

            var userAllowed =
                ticket.Status == TicketStatus.Resolved &&
                (newStatus == TicketStatus.Closed || newStatus == TicketStatus.InProgress);

            if (!userAllowed)
                throw new UnauthorizedAccessException("Users can only close or reopen their own Resolved tickets.");
        }
    }

    private static byte[] ParseAndVerifyRowVersion(Ticket ticket, string rowVersionBase64)
    {
        byte[] clientRowVersion;
        try
        {
            clientRowVersion = Convert.FromBase64String(rowVersionBase64);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Invalid RowVersion concurrency token.");
        }

        if (!ticket.RowVersion.SequenceEqual(clientRowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "This ticket was modified by another user. Refresh the board and try again.");
        }

        return clientRowVersion;
    }

    private static DateTime CalculateSlaDueDate(DateTime createdUtc, TicketPriority priority) => priority switch
    {
        TicketPriority.Critical => createdUtc.AddHours(4),
        TicketPriority.High => createdUtc.AddHours(12),
        TicketPriority.Medium => createdUtc.AddHours(24),
        TicketPriority.Low => createdUtc.AddHours(72),
        _ => createdUtc.AddHours(24)
    };

    private static TicketResponse MapToResponse(Ticket t, int commentCount)
    {
        var comparisonTime = t.ResolvedAtUtc ?? DateTime.UtcNow;
        var isBreached = comparisonTime > t.SlaDueAtUtc;

        return new TicketResponse(
            t.Id,
            t.TicketNumber,
            t.Title,
            t.Description,
            t.Priority,
            t.Status,
            t.CreatedByUserId,
            t.CreatedByUser.FullName,
            t.AssignedToUserId,
            t.AssignedToUser?.FullName,
            t.CreatedAtUtc,
            t.SlaDueAtUtc,
            t.ResolvedAtUtc,
            isBreached,
            Convert.ToBase64String(t.RowVersion),
            commentCount
        );
    }
}