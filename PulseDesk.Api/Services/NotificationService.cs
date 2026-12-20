using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PulseDesk.Api.Data;
using PulseDesk.Api.DTOs;
using PulseDesk.Api.Hubs;
using PulseDesk.Api.Models;

namespace PulseDesk.Api.Services;

public class NotificationService(
    AppDbContext context,
    IHubContext<NotificationHub> hubContext) : INotificationService
{
    public async Task NotifyUsersAsync(
        IEnumerable<int> recipientUserIds,
        int? ticketId,
        string type,
        string title,
        string message)
    {
        var uniqueRecipients = recipientUserIds.Distinct().ToList();
        if (uniqueRecipients.Count == 0) return;

        var now = DateTime.UtcNow;
        var records = uniqueRecipients.Select(userId => new AppNotification
        {
            RecipientUserId = userId,
            TicketId = ticketId,
            Type = type,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAtUtc = now
        }).ToList();

        context.Notifications.AddRange(records);
        await context.SaveChangesAsync();

        // Push real-time alerts to each recipient's active WebSocket connections
        var pushTasks = records.Select(record =>
        {
            var payload = MapToResponse(record);
            return hubContext.Clients
                .User(record.RecipientUserId.ToString())
                .SendAsync("ReceiveNotification", payload);
        });

        await Task.WhenAll(pushTasks);
    }

    public async Task<List<NotificationResponse>> GetForUserAsync(int userId)
    {
        return await context.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(30)
            .Select(n => new NotificationResponse(
                n.Id,
                n.TicketId,
                n.Type,
                n.Title,
                n.Message,
                n.IsRead,
                n.CreatedAtUtc
            ))
            .ToListAsync();
    }

    public async Task MarkAsReadAsync(int notificationId, int userId)
    {
        var notification = await context.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == userId)
            ?? throw new KeyNotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await context.SaveChangesAsync();
        }
    }

    public async Task MarkAllAsReadAsync(int userId)
    {
        await context.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
    }

    private static NotificationResponse MapToResponse(AppNotification n) => new(
        n.Id,
        n.TicketId,
        n.Type,
        n.Title,
        n.Message,
        n.IsRead,
        n.CreatedAtUtc
    );
}