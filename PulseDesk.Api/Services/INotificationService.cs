using PulseDesk.Api.DTOs;

namespace PulseDesk.Api.Services;

public interface INotificationService
{
    Task NotifyUsersAsync(
        IEnumerable<int> recipientUserIds,
        int? ticketId,
        string type,
        string title,
        string message);

    Task<List<NotificationResponse>> GetForUserAsync(int userId);
    Task MarkAsReadAsync(int notificationId, int userId);
    Task MarkAllAsReadAsync(int userId);
}