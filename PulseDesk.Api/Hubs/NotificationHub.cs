using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PulseDesk.Api.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}