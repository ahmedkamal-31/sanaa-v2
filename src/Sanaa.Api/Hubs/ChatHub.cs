using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;

namespace Sanaa.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ApplicationDbContext _db;
    public ChatHub(ApplicationDbContext db) => _db = db;

    private int UserId => int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{UserId}");
        await base.OnConnectedAsync();
    }

    public async Task JoinConversation(int conversationId)
    {
        var conv = await _db.Conversations
            .Include(c => c.CraftsmanProfile)
            .FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conv == null) return;
        if (conv.CustomerId != UserId && conv.CraftsmanProfile.UserId != UserId) return;
        await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
    }

    public async Task LeaveConversation(int conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
    }
}
