using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Authorize]
public class ReportsController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly NotificationService _notifications;
    public ReportsController(ApplicationDbContext db, NotificationService notifications)
    { _db = db; _notifications = notifications; }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateReportRequest req)
    {
        if (!Enum.TryParse<ReportTargetType>(req.TargetType, true, out var targetType))
            return BadRequest(new { error = new { code = "invalid_target", message = "نوع البلاغ غير صالح" } });

        if (targetType == ReportTargetType.Craftsman)
        {
            if (req.CraftsmanProfileId == null)
                return BadRequest(new { error = new { code = "invalid_target", message = "يجب تحديد الصنايعي" } });
            var profile = await _db.CraftsmanProfiles.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == req.CraftsmanProfileId);
            if (profile == null)
                return NotFound(new { error = new { code = "not_found", message = "الصنايعي غير موجود" } });
            if (profile.UserId == UserId)
                return BadRequest(new { error = new { code = "self_report", message = "لا يمكنك الإبلاغ عن نفسك" } });
            var existing = await _db.Reports.AnyAsync(r => r.ReporterUserId == UserId && r.CraftsmanProfileId == profile.Id);
            if (existing)
                return Conflict(new { error = new { code = "duplicate", message = "لقد أرسلت بلاغًا عن هذا الصنايعي من قبل" } });
            var report = new Report { ReporterUserId = UserId, TargetType = targetType, CraftsmanProfileId = profile.Id, Reason = req.Reason.Trim() };
            _db.Reports.Add(report);
            await _db.SaveChangesAsync();
            await NotifyAdmins("بلاغ جديد عن صنايعي", $"بلاغ عن {profile.User.FullName}: {report.Reason}");
            return Ok(new { id = report.Id });
        }
        else
        {
            if (req.ReviewId == null)
                return BadRequest(new { error = new { code = "invalid_target", message = "يجب تحديد التقييم" } });
            var review = await _db.Reviews.Include(r => r.Customer).FirstOrDefaultAsync(r => r.Id == req.ReviewId);
            if (review == null)
                return NotFound(new { error = new { code = "not_found", message = "التقييم غير موجود" } });
            if (review.CustomerId == UserId)
                return BadRequest(new { error = new { code = "self_report", message = "لا يمكنك الإبلاغ عن تقييمك" } });
            var existing = await _db.Reports.AnyAsync(r => r.ReporterUserId == UserId && r.ReviewId == review.Id);
            if (existing)
                return Conflict(new { error = new { code = "duplicate", message = "لقد أرسلت بلاغًا عن هذا التقييم من قبل" } });
            var report = new Report { ReporterUserId = UserId, TargetType = targetType, ReviewId = review.Id, Reason = req.Reason.Trim() };
            _db.Reports.Add(report);
            await _db.SaveChangesAsync();
            await NotifyAdmins("بلاغ جديد عن تقييم", report.Reason);
            return Ok(new { id = report.Id });
        }
    }

    private async Task NotifyAdmins(string title, string body)
    {
        var adminIds = await _db.UserRoles.Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .Where(x => x.Name == "Admin").Select(x => x.UserId).ToListAsync();
        foreach (var id in adminIds)
            await _notifications.NotifyAsync(id, title, body, NotificationType.General);
    }
}
