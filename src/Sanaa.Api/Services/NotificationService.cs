using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Hubs;
using Sanaa.Api.Models;

namespace Sanaa.Api.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<ChatHub> _hub;
    public NotificationService(ApplicationDbContext db, IHubContext<ChatHub> hub)
    { _db = db; _hub = hub; }

    public async Task NotifyAsync(int userId, string title, string body, NotificationType type, string? relatedEntityId = null)
    {
        var n = new Notification { UserId = userId, Title = title, Body = body, Type = type, RelatedEntityId = relatedEntityId };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync();
        await _hub.Clients.Group($"user_{userId}").SendAsync("notification", new { n.Id, n.Title, n.Body, Type = n.Type.ToString(), n.RelatedEntityId, n.CreatedAt });
    }
}
