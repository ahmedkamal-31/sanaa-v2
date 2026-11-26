using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Controllers;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly NotificationService _notifications;
    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users, NotificationService notifications)
    { _db = db; _users = users; _notifications = notifications; }

    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardDto>> Dashboard()
    {
        var totalUsers = await _db.Users.CountAsync();
        var totalCraftsmen = await _db.CraftsmanProfiles.CountAsync();
        var pendingCraftsmen = await _db.CraftsmanProfiles.CountAsync(p => p.ApprovalStatus == ApprovalStatus.Pending);
        var totalBookings = await _db.Bookings.CountAsync();
        var pendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending);
        var completedBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed);
        var totalReviews = await _db.Reviews.CountAsync();
        var totalCustomers = totalUsers - totalCraftsmen - 1; // users minus craftsmen minus admin

        var recentUsers = await _db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).Take(8)
            .Select(u => new AdminUserRow(u.Id, u.FullName, u.Email ?? "", "", u.IsActive, u.CreatedAt, null))
            .ToListAsync();
        // Fill roles + approval statuses
        var enriched = new List<AdminUserRow>();
        foreach (var row in recentUsers)
        {
            var u = await _users.FindByIdAsync(row.Id.ToString());
            var roles = u != null ? await _users.GetRolesAsync(u) : new List<string>();
            var approval = await _db.CraftsmanProfiles.Where(p => p.UserId == row.Id).Select(p => p.ApprovalStatus.ToString()).FirstOrDefaultAsync();
            enriched.Add(row with { Role = roles.FirstOrDefault() ?? "", ApprovalStatus = approval });
        }

        var recentBookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Customer).Include(b => b.CraftsmanProfile).ThenInclude(c => c.User)
            .Include(b => b.ServiceCategory).Include(b => b.Review).Include(b => b.Attachments)
            .OrderByDescending(b => b.CreatedAt).Take(8).ToListAsync();

        return Ok(new AdminDashboardDto(totalUsers, totalCustomers, totalCraftsmen, pendingCraftsmen,
            totalBookings, pendingBookings, completedBookings, totalReviews,
            enriched, recentBookings.Select(b => BookingsController.ToDto(b, true)).ToList()));
    }

    [HttpGet("users")]
    public async Task<ActionResult<object>> Users([FromQuery] string? q, [FromQuery] string? role, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(u => u.FullName.Contains(term) || (u.Email != null && u.Email.Contains(term)));
        }
        var all = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
        var rows = new List<AdminUserRow>();
        foreach (var u in all)
        {
            var managed = await _users.FindByIdAsync(u.Id.ToString());
            var roles = managed != null ? await _users.GetRolesAsync(managed) : new List<string>();
            var r = roles.FirstOrDefault() ?? "";
            if (!string.IsNullOrWhiteSpace(role) && !r.Equals(role, StringComparison.OrdinalIgnoreCase)) continue;
            var approval = await _db.CraftsmanProfiles.Where(p => p.UserId == u.Id).Select(p => p.ApprovalStatus.ToString()).FirstOrDefaultAsync();
            rows.Add(new AdminUserRow(u.Id, u.FullName, u.Email ?? "", r, u.IsActive, u.CreatedAt, approval));
        }
        var total = rows.Count;
        return Ok(new PagedResult<AdminUserRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpPut("users/{id:int}/suspend")]
    public async Task<ActionResult> SuspendUser(int id)
    {
        if (id == UserId) return BadRequest(new { error = new { code = "self_suspend", message = "لا يمكنك إيقاف حسابك" } });
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { error = new { code = "not_found", message = "المستخدم غير موجود" } });
        user.IsActive = false;
        await _db.SaveChangesAsync();
        await _users.UpdateSecurityStampAsync(user); // revoke existing tokens immediately
        return NoContent();
    }

    [HttpPut("users/{id:int}/activate")]
    public async Task<ActionResult> ActivateUser(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { error = new { code = "not_found", message = "المستخدم غير موجود" } });
        user.IsActive = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("craftsmen")]
    public async Task<ActionResult<object>> Craftsmen([FromQuery] string? status, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.CraftsmanProfiles.AsNoTracking().Include(p => p.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApprovalStatus>(status, true, out var st))
            query = query.Where(p => p.ApprovalStatus == st);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.User.FullName.Contains(term) || p.Profession.Contains(term));
        }
        var total = await query.CountAsync();
        var items = await query.OrderBy(p => p.ApprovalStatus).ThenByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.Id, Name = p.User.FullName, p.User.Email, p.Profession, p.City, p.Area,
                ApprovalStatus = p.ApprovalStatus.ToString(), p.AverageRating, p.ReviewCount, p.ExperienceYears, p.CreatedAt
            }).ToListAsync();
        return Ok(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpPut("craftsmen/{id:int}/approve")]
    public async Task<ActionResult> Approve(int id)
    {
        var p = await _db.CraftsmanProfiles.FindAsync(id);
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الحرفي غير موجود" } });
        p.ApprovalStatus = ApprovalStatus.Approved;
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _notifications.NotifyAsync(p.UserId, "تم اعتماد حسابك", "يمكنك الآن استقبال طلبات الحجز", NotificationType.AccountApproved);
        return NoContent();
    }

    [HttpPut("craftsmen/{id:int}/reject")]
    public async Task<ActionResult> Reject(int id, [FromBody] RejectCraftsmanRequest? req)
    {
        var p = await _db.CraftsmanProfiles.FindAsync(id);
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الحرفي غير موجود" } });
        p.ApprovalStatus = ApprovalStatus.Rejected;
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _notifications.NotifyAsync(p.UserId, "تم رفض طلب الانضمام",
            string.IsNullOrEmpty(req?.Reason) ? "تواصل مع إدارة المنصة لمزيد من التفاصيل" : req.Reason, NotificationType.AccountRejected);
        return NoContent();
    }

    [HttpPut("reviews/{id:int}/hide")]
    public async Task<ActionResult> HideReview(int id)
    {
        var r = await _db.Reviews.FindAsync(id);
        if (r == null) return NotFound(new { error = new { code = "not_found", message = "التقييم غير موجود" } });
        r.IsVisible = false;
        await _db.SaveChangesAsync();
        await RecomputeRating(r.CraftsmanProfileId);
        return NoContent();
    }

    [HttpPut("reviews/{id:int}/show")]
    public async Task<ActionResult> ShowReview(int id)
    {
        var r = await _db.Reviews.FindAsync(id);
        if (r == null) return NotFound(new { error = new { code = "not_found", message = "التقييم غير موجود" } });
        r.IsVisible = true;
        await _db.SaveChangesAsync();
        await RecomputeRating(r.CraftsmanProfileId);
        return NoContent();
    }

    [HttpGet("reports")]
    public async Task<ActionResult<object>> Reports([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.Reports.AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.CraftsmanProfile).ThenInclude(c => c!.User)
            .Include(r => r.Review)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReportStatus>(status, true, out var st))
            query = query.Where(r => r.Status == st);
        var total = await query.CountAsync();
        var items = await query.OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new ReportDto(r.Id, r.TargetType.ToString(), r.CraftsmanProfileId,
                r.CraftsmanProfile != null ? r.CraftsmanProfile.User.FullName : null,
                r.ReviewId, r.Review != null ? (r.Review.Comment ?? "").Substring(0, Math.Min(80, (r.Review.Comment ?? "").Length)) : null,
                r.Reporter.FullName, r.Reason, r.Status.ToString(), r.CreatedAt, r.ResolvedAt, r.ResolutionNote))
            .ToListAsync();
        return Ok(new PagedResult<ReportDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpPut("reports/{id:int}/resolve")]
    public async Task<ActionResult> ResolveReport(int id, [FromBody] ResolveReportRequest? req)
    {
        var report = await _db.Reports.FindAsync(id);
        if (report == null) return NotFound(new { error = new { code = "not_found", message = "البلاغ غير موجود" } });
        if (report.Status != ReportStatus.Open) return BadRequest(new { error = new { code = "already_handled", message = "تمت معالجة هذا البلاغ من قبل" } });
        report.Status = ReportStatus.Resolved;
        report.ResolvedAt = DateTime.UtcNow;
        report.ResolvedByAdminId = UserId;
        report.ResolutionNote = req?.Note;
        await _db.SaveChangesAsync();
        await _notifications.NotifyAsync(report.ReporterUserId, "تمت معالجة بلاغك", "شكرًا لك، راجعت الإدارة البلاغ واتخذت الإجراء المناسب", NotificationType.General);
        return NoContent();
    }

    [HttpPut("reports/{id:int}/dismiss")]
    public async Task<ActionResult> DismissReport(int id, [FromBody] ResolveReportRequest? req)
    {
        var report = await _db.Reports.FindAsync(id);
        if (report == null) return NotFound(new { error = new { code = "not_found", message = "البلاغ غير موجود" } });
        if (report.Status != ReportStatus.Open) return BadRequest(new { error = new { code = "already_handled", message = "تمت معالجة هذا البلاغ من قبل" } });
        report.Status = ReportStatus.Dismissed;
        report.ResolvedAt = DateTime.UtcNow;
        report.ResolvedByAdminId = UserId;
        report.ResolutionNote = req?.Note;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task RecomputeRating(int profileId)
    {
        var profile = await _db.CraftsmanProfiles.FindAsync(profileId);
        if (profile == null) return;
        var ratings = await _db.Reviews.Where(x => x.CraftsmanProfileId == profileId && x.IsVisible).Select(x => x.Rating).ToListAsync();
        profile.ReviewCount = ratings.Count;
        profile.AverageRating = ratings.Count > 0 ? Math.Round(ratings.Average(), 1) : 0;
        await _db.SaveChangesAsync();
    }
}
