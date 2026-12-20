using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PulseDesk.Api.Data;
using PulseDesk.Api.Models;
using PulseDesk.Api.Options;
using PulseDesk.Api.Services;

namespace PulseDesk.Api.Workers;

public sealed class SlaMonitorWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<SlaMonitorOptions> options,
    ILogger<SlaMonitorWorker> logger) : BackgroundService
{
    private readonly SlaMonitorOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.CheckIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        logger.LogInformation(
            "SLA Monitor started. Checking every {Interval}s (warning threshold: {WarnMins}m).",
            interval.TotalSeconds,
            _options.WarningMinutesBeforeDue);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await CheckActiveTicketsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Catch transient DB/network errors so the background loop never dies
                    logger.LogError(ex, "SLA Monitor pass failed; retrying on next tick.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("SLA Monitor stopping gracefully.");
        }
    }

    private async Task CheckActiveTicketsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTime.UtcNow;
        var warningCutoff = now.AddMinutes(_options.WarningMinutesBeforeDue);

        // Fetch only active tickets that are either breached or inside the warning window
        // and still need an alert sent
        var candidates = await db.Tickets
            .Where(t =>
                (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) &&
                (
                    (t.SlaDueAtUtc <= now && t.SlaBreachNotifiedAtUtc == null) ||
                    (t.SlaDueAtUtc > now && t.SlaDueAtUtc <= warningCutoff && t.SlaWarningSentAtUtc == null)
                ))
            .ToListAsync(ct);

        if (candidates.Count == 0) return;

        var adminIds = await db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Admin)
            .Select(u => u.Id)
            .ToListAsync(ct);

        var alertsToSend = new List<(List<int> Recipients, int TicketId, string Type, string Title, string Message)>();

        foreach (var ticket in candidates)
        {
            var recipients = new List<int>(adminIds);
            if (ticket.AssignedToUserId.HasValue)
                recipients.Add(ticket.AssignedToUserId.Value);

            if (ticket.SlaDueAtUtc <= now && ticket.SlaBreachNotifiedAtUtc is null)
            {
                ticket.SlaBreachNotifiedAtUtc = now;
                ticket.SlaWarningSentAtUtc ??= now; // Skip redundant warning if already breached

                alertsToSend.Add((
                    recipients,
                    ticket.Id,
                    "SlaBreached",
                    $"SLA Breached: {ticket.TicketNumber}",
                    $"\"{ticket.Title}\" ({ticket.Priority}) has missed its SLA deadline."
                ));
            }
            else if (ticket.SlaDueAtUtc <= warningCutoff && ticket.SlaWarningSentAtUtc is null)
            {
                ticket.SlaWarningSentAtUtc = now;
                var minutesLeft = Math.Max(1, (int)Math.Ceiling((ticket.SlaDueAtUtc - now).TotalMinutes));

                alertsToSend.Add((
                    recipients,
                    ticket.Id,
                    "SlaWarning",
                    $"SLA At Risk: {ticket.TicketNumber}",
                    $"\"{ticket.Title}\" ({ticket.Priority}) will breach SLA in ~{minutesLeft} min."
                ));
            }
        }

        // Persist escalation timestamps BEFORE broadcasting so failed saves never cause duplicate alerts
        await db.SaveChangesAsync(ct);

        foreach (var alert in alertsToSend)
        {
            await notificationService.NotifyUsersAsync(
                alert.Recipients,
                alert.TicketId,
                alert.Type,
                alert.Title,
                alert.Message);
        }

        logger.LogInformation("SLA Monitor dispatched {Count} escalation alert(s).", alertsToSend.Count);
    }
}