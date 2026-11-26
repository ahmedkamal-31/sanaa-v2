using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;

namespace Sanaa.Api.Controllers;

[Authorize]
public class NotificationsController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    public NotificationsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<object>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == UserId).OrderByDescending(n => n.CreatedAt);
        var total = await query.CountAsync();
        var unread = await _db.Notifications.CountAsync(n => n.UserId == UserId && !n.IsRead);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.Type.ToString(), n.RelatedEntityId, n.IsRead, n.CreatedAt))
            .ToListAsync();
        return Ok(new { unreadCount = unread, result = new PagedResult<NotificationDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)) });
    }

    [HttpPut("{id:int}/read")]
    public async Task<ActionResult> MarkRead(int id)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (n == null) return NotFound(new { error = new { code = "not_found", message = "الإشعار غير موجود" } });
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<ActionResult> MarkAllRead()
    {
        await _db.Notifications.Where(n => n.UserId == UserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}
