using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Hubs;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Authorize]
[Route("api/conversations")]
public class ConversationsController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<ChatHub> _hub;
    private readonly NotificationService _notifications;
    public ConversationsController(ApplicationDbContext db, IHubContext<ChatHub> hub, NotificationService notifications)
    { _db = db; _hub = hub; _notifications = notifications; }

    [HttpGet]
    public async Task<ActionResult<List<ConversationDto>>> List()
    {
        var convs = await _db.Conversations.AsNoTracking()
            .Include(c => c.Customer)
            .Include(c => c.CraftsmanProfile).ThenInclude(p => p.User)
            .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(1))
            .Where(c => c.CustomerId == UserId || c.CraftsmanProfile.UserId == UserId)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ToListAsync();

        var result = convs.Select(c =>
        {
            bool iAmCustomer = c.CustomerId == UserId;
            var other = iAmCustomer ? c.CraftsmanProfile.User : c.Customer;
            var last = c.Messages.FirstOrDefault();
            var unread = _db.Messages.Count(m => m.ConversationId == c.Id && m.SenderId != UserId && !m.IsRead);
            return new ConversationDto(c.Id, other.Id, other.FullName, other.ProfileImageUrl,
                iAmCustomer ? "Craftsman" : "Customer", c.CraftsmanProfileId,
                last?.Content, c.LastMessageAt, unread);
        }).ToList();
        return Ok(result);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<ActionResult<ConversationDto>> Create(CreateConversationRequest req)
    {
        var profile = await _db.CraftsmanProfiles.Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == req.CraftsmanProfileId);
        if (profile == null || profile.ApprovalStatus != ApprovalStatus.Approved)
            return NotFound(new { error = new { code = "not_found", message = "الحرفي غير موجود" } });
        if (profile.UserId == UserId)
            return BadRequest(new { error = new { code = "self_conversation", message = "لا يمكنك مراسلة نفسك" } });

        var existing = await _db.Conversations.Include(c => c.CraftsmanProfile).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(c => c.CustomerId == UserId && c.CraftsmanProfileId == profile.Id);
        if (existing != null)
            return Ok(new ConversationDto(existing.Id, profile.UserId, profile.User.FullName, profile.User.ProfileImageUrl,
                "Craftsman", profile.Id, null, existing.LastMessageAt, 0));

        var conv = new Conversation { CustomerId = UserId, CraftsmanProfileId = profile.Id };
        _db.Conversations.Add(conv);
        await _db.SaveChangesAsync();
        return Created($"/api/conversations/{conv.Id}",
            new ConversationDto(conv.Id, profile.UserId, profile.User.FullName, profile.User.ProfileImageUrl, "Craftsman", profile.Id, null, null, 0));
    }

    [HttpGet("{id:int}/messages")]
    public async Task<ActionResult<PagedResult<MessageDto>>> Messages(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var conv = await GetWithAccess(id);
        if (conv == null) return NotFound(new { error = new { code = "not_found", message = "المحادثة غير موجودة" } });
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Messages.Where(m => m.ConversationId == id).OrderByDescending(m => m.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Include(m => m.Sender)
            .Select(m => new MessageDto(m.Id, m.SenderId, m.Sender.FullName, m.Content, m.IsRead, m.SenderId == UserId, m.CreatedAt))
            .ToListAsync();
        items.Reverse();

        // Mark incoming messages as read
        var unread = await _db.Messages.Where(m => m.ConversationId == id && m.SenderId != UserId && !m.IsRead).ToListAsync();
        if (unread.Count > 0)
        {
            foreach (var m in unread) m.IsRead = true;
            await _db.SaveChangesAsync();
        }
        return Ok(new PagedResult<MessageDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpPost("{id:int}/messages")]
    public async Task<ActionResult<MessageDto>> Send(int id, SendMessageRequest req)
    {
        var conv = await GetWithAccess(id);
        if (conv == null) return NotFound(new { error = new { code = "not_found", message = "المحادثة غير موجودة" } });

        var msg = new Message { ConversationId = id, SenderId = UserId, Content = req.Content.Trim() };
        _db.Messages.Add(msg);
        conv.LastMessageAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var sender = await _db.Users.FindAsync(UserId);
        var dto = new MessageDto(msg.Id, msg.SenderId, sender?.FullName ?? "", msg.Content, false, true, msg.CreatedAt);
        await _hub.Clients.Group($"conversation_{id}").SendAsync("message", dto);

        var recipientId = conv.CustomerId == UserId ? conv.CraftsmanProfile.UserId : conv.CustomerId;
        await _hub.Clients.Group($"user_{recipientId}").SendAsync("message", dto);
        await _notifications.NotifyAsync(recipientId, "رسالة جديدة",
            $"{sender?.FullName}: {(msg.Content.Length > 60 ? msg.Content[..60] + "…" : msg.Content)}",
            NotificationType.NewMessage, conv.Id.ToString());

        return Ok(dto);
    }

    private async Task<Conversation?> GetWithAccess(int id)
    {
        var conv = await _db.Conversations.Include(c => c.CraftsmanProfile).FirstOrDefaultAsync(c => c.Id == id);
        if (conv == null) return null;
        if (conv.CustomerId != UserId && conv.CraftsmanProfile.UserId != UserId && !IsInRole("Admin")) return null;
        return conv;
    }
}
