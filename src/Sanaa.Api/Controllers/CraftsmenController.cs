using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

public class CraftsmenController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly FileStorageService _files;
    public CraftsmenController(ApplicationDbContext db, FileStorageService files) { _db = db; _files = files; }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CraftsmanListItemDto>>> Search(
        [FromQuery] string? q, [FromQuery] int? categoryId, [FromQuery] string? city,
        [FromQuery] double? minRating, [FromQuery] string? sort,
        [FromQuery] double? lat, [FromQuery] double? lng,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.CraftsmanProfiles.AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Categories).ThenInclude(cc => cc.ServiceCategory)
            .Include(c => c.Availability)
            .Include(c => c.UnavailableDates)
            .Where(c => c.ApprovalStatus == ApprovalStatus.Approved && c.User.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c => c.User.FullName.Contains(term) || c.Profession.Contains(term) ||
                                     (c.Skills != null && c.Skills.Contains(term)) || c.Description.Contains(term));
        }
        if (categoryId.HasValue)
            query = query.Where(c => c.Categories.Any(cc => cc.ServiceCategoryId == categoryId.Value));
        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(c => c.City.Contains(city.Trim()));
        if (minRating.HasValue)
            query = query.Where(c => c.AverageRating >= minRating.Value);

        var all = await query.ToListAsync();

        // AvailableToday is derived from the craftsman's real schedule: today's
        // working window must still be open, the date must not be marked
        // unavailable, and no active booking may occupy the window.
        var nowCairo = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CairoTz);
        var today = DateOnly.FromDateTime(nowCairo);
        var nowTime = TimeOnly.FromDateTime(nowCairo);
        var bookedToday = await LoadBookedTimesToday(all.Select(c => c.Id).ToList(), today);
        var items = all.Select(c => new CraftsmanListItemDto(
            c.Id, c.User.FullName, c.User.ProfileImageUrl, c.Profession,
            c.Description.Length > 120 ? c.Description[..120] + "…" : c.Description,
            c.AverageRating, c.ReviewCount, c.ExperienceYears, c.City, c.Area,
            c.Categories.Select(cc => cc.ServiceCategory.Name).ToList(),
            lat.HasValue && lng.HasValue && c.Latitude.HasValue && c.Longitude.HasValue
                ? Math.Round(GeoService.DistanceKm(lat.Value, lng.Value, c.Latitude.Value, c.Longitude.Value), 1) : null,
            ComputeAvailableToday(c, today, nowTime, bookedToday),
            c.User.IsDemo
        ));

        items = sort switch
        {
            "rating" => items.OrderByDescending(i => i.AverageRating).ThenByDescending(i => i.ReviewCount),
            "experience" => items.OrderByDescending(i => i.ExperienceYears),
            "distance" when lat.HasValue && lng.HasValue => items.OrderBy(i => i.DistanceKm ?? double.MaxValue),
            _ => items.OrderByDescending(i => i.AverageRating).ThenByDescending(i => i.ReviewCount)
        };

        var list = items.ToList();
        var total = list.Count;
        var pageItems = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Ok(new PagedResult<CraftsmanListItemDto>(pageItems, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpGet("nearby")]
    public async Task<ActionResult<List<CraftsmanListItemDto>>> Nearby([FromQuery] double lat, [FromQuery] double lng, [FromQuery] double radiusKm = 25)
    {
        var all = await _db.CraftsmanProfiles.AsNoTracking()
            .Include(c => c.User).Include(c => c.Categories).ThenInclude(cc => cc.ServiceCategory).Include(c => c.Availability).Include(c => c.UnavailableDates)
            .Where(c => c.ApprovalStatus == ApprovalStatus.Approved && c.User.IsActive && c.Latitude != null && c.Longitude != null)
            .ToListAsync();
        var nowCairoN = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CairoTz);
        var todayN = DateOnly.FromDateTime(nowCairoN);
        var nowTimeN = TimeOnly.FromDateTime(nowCairoN);
        var bookedTodayN = await LoadBookedTimesToday(all.Select(c => c.Id).ToList(), todayN);
        var items = all
            .Select(c => new { c, dist = GeoService.DistanceKm(lat, lng, c.Latitude!.Value, c.Longitude!.Value) })
            .Where(x => x.dist <= radiusKm)
            .OrderBy(x => x.dist)
            .Take(50)
            .Select(x => new CraftsmanListItemDto(x.c.Id, x.c.User.FullName, x.c.User.ProfileImageUrl, x.c.Profession,
                x.c.Description.Length > 120 ? x.c.Description[..120] + "…" : x.c.Description,
                x.c.AverageRating, x.c.ReviewCount, x.c.ExperienceYears, x.c.City, x.c.Area,
                x.c.Categories.Select(cc => cc.ServiceCategory.Name).ToList(), Math.Round(x.dist, 1),
                ComputeAvailableToday(x.c, todayN, nowTimeN, bookedTodayN), x.c.User.IsDemo))
            .ToList();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CraftsmanDetailsDto>> Details(int id)
    {
        var c = await _db.CraftsmanProfiles.AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Categories).ThenInclude(cc => cc.ServiceCategory)
            .Include(x => x.Portfolio.OrderByDescending(p => p.CreatedAt))
            .Include(x => x.Availability)
            .Include(x => x.UnavailableDates)
            .FirstOrDefaultAsync(x => x.Id == id && x.ApprovalStatus == ApprovalStatus.Approved && x.User.IsActive);
        if (c == null) return NotFound(new { error = new { code = "not_found", message = "الحرفي غير موجود" } });

        var reviews = await _db.Reviews.AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.CraftsmanProfileId == id && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt).Take(10)
            .Select(r => new ReviewDto(r.Id, r.BookingId, r.Customer.FullName, r.Rating, r.Comment, r.CreatedAt, r.Customer.IsDemo))
            .ToListAsync();

        return Ok(new CraftsmanDetailsDto(c.Id, c.User.FullName, c.User.ProfileImageUrl, c.Profession,
            c.Description, c.Skills, c.ExperienceYears, c.AverageRating, c.ReviewCount, c.City, c.Area, c.ServiceRadiusKm,
            c.Categories.Select(cc => new CategoryBriefDto(cc.ServiceCategory.Id, cc.ServiceCategory.Name)).ToList(),
            c.Portfolio.Select(p => new PortfolioItemDto(p.Id, p.Title, p.Description, p.ImageUrl, p.CreatedAt)).ToList(),
            c.Availability.OrderBy(a => a.DayOfWeek).Select(a => new AvailabilitySlotDto(a.DayOfWeek, a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm"), a.IsAvailable)).ToList(),
            c.UnavailableDates.Select(u => u.Date).ToList(),
            reviews, c.CreatedAt, c.User.IsDemo));
    }

    [HttpGet("{id:int}/reviews")]
    public async Task<ActionResult<PagedResult<ReviewDto>>> Reviews(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
        var query = _db.Reviews.AsNoTracking().Include(r => r.Customer)
            .Where(r => r.CraftsmanProfileId == id && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new ReviewDto(r.Id, r.BookingId, r.Customer.FullName, r.Rating, r.Comment, r.CreatedAt, r.Customer.IsDemo))
            .ToListAsync();
        return Ok(new PagedResult<ReviewDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpGet("{id:int}/portfolio")]
    public async Task<ActionResult<List<PortfolioItemDto>>> Portfolio(int id)
    {
        var items = await _db.PortfolioItems.AsNoTracking()
            .Where(p => p.CraftsmanProfileId == id)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PortfolioItemDto(p.Id, p.Title, p.Description, p.ImageUrl, p.CreatedAt))
            .ToListAsync();
        return Ok(items);
    }

    // ---------- Craftsman self-management ----------

    private async Task<CraftsmanProfile?> MyProfile() =>
        await _db.CraftsmanProfiles.Include(c => c.User).FirstOrDefaultAsync(p => p.UserId == UserId);

    [Authorize(Roles = "Craftsman")]
    [HttpPut("profile")]
    public async Task<ActionResult> UpdateProfile(UpdateCraftsmanProfileRequest req)
    {
        var p = await _db.CraftsmanProfiles.Include(x => x.User).Include(x => x.Categories).FirstOrDefaultAsync(x => x.UserId == UserId);
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });

        if (req.FullName != null) p.User.FullName = req.FullName.Trim();
        if (req.Profession != null) p.Profession = req.Profession.Trim();
        if (req.Description != null) p.Description = req.Description.Trim();
        if (req.Skills != null) p.Skills = req.Skills.Trim();
        if (req.ExperienceYears.HasValue) p.ExperienceYears = req.ExperienceYears.Value;
        if (req.City != null) p.City = req.City.Trim();
        if (req.Area != null) p.Area = req.Area.Trim();
        if (req.ServiceRadiusKm.HasValue) p.ServiceRadiusKm = req.ServiceRadiusKm.Value;
        if (req.Latitude.HasValue) p.Latitude = req.Latitude;
        if (req.Longitude.HasValue) p.Longitude = req.Longitude;
        if (req.Phone != null) p.User.PhoneNumber = req.Phone.Trim();
        if (req.CategoryIds != null)
        {
            var valid = await _db.ServiceCategories.Where(c => req.CategoryIds.Contains(c.Id) && c.IsActive).Select(c => c.Id).ToListAsync();
            if (valid.Count == 0) return BadRequest(new { error = new { code = "invalid_categories", message = "اختر تصنيفاً صحيحاً واحداً على الأقل" } });
            _db.CraftsmanCategories.RemoveRange(p.Categories);
            foreach (var catId in valid.Distinct())
                _db.CraftsmanCategories.Add(new CraftsmanCategory { CraftsmanProfileId = p.Id, ServiceCategoryId = catId });
        }
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Craftsman")]
    [HttpPut("availability")]
    public async Task<ActionResult> SetAvailability(SetAvailabilityRequest req)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });

        var slots = new List<CraftsmanAvailability>();
        foreach (var s in req.Slots)
        {
            if (!TimeOnly.TryParse(s.StartTime, out var start) || !TimeOnly.TryParse(s.EndTime, out var end) || end <= start)
                return BadRequest(new { error = new { code = "invalid_slot", message = "تأكد من صيغة الوقت وأن النهاية بعد البداية" } });
            if (slots.Any(x => x.DayOfWeek == s.DayOfWeek && start < x.EndTime && x.StartTime < end))
                return BadRequest(new { error = new { code = "overlap", message = "توجد فترات متداخلة في نفس اليوم" } });
            slots.Add(new CraftsmanAvailability { CraftsmanProfileId = p.Id, DayOfWeek = s.DayOfWeek, StartTime = start, EndTime = end, IsAvailable = s.IsAvailable });
        }
        var existing = _db.CraftsmanAvailabilities.Where(a => a.CraftsmanProfileId == p.Id);
        _db.CraftsmanAvailabilities.RemoveRange(existing);
        _db.CraftsmanAvailabilities.AddRange(slots);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Craftsman")]
    [HttpPost("unavailable-dates")]
    public async Task<ActionResult> AddUnavailableDate(UnavailableDateRequest req)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        if (req.Date < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            return BadRequest(new { error = new { code = "past_date", message = "لا يمكن إضافة تاريخ سابق" } });
        if (await _db.UnavailableDates.AnyAsync(u => u.CraftsmanProfileId == p.Id && u.Date == req.Date))
            return Conflict(new { error = new { code = "duplicate", message = "هذا التاريخ مضاف بالفعل" } });
        _db.UnavailableDates.Add(new UnavailableDate { CraftsmanProfileId = p.Id, Date = req.Date, Reason = req.Reason?.Trim() });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Craftsman")]
    [HttpDelete("unavailable-dates/{date}")]
    public async Task<ActionResult> RemoveUnavailableDate(DateOnly date)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        var row = await _db.UnavailableDates.FirstOrDefaultAsync(u => u.CraftsmanProfileId == p.Id && u.Date == date);
        if (row == null) return NotFound(new { error = new { code = "not_found", message = "التاريخ غير موجود" } });
        _db.UnavailableDates.Remove(row);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Craftsman")]
    [HttpPost("profile-image")]
    public async Task<ActionResult> UploadProfileImage(IFormFile file)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        var url = await _files.SaveImageAsync(file, "profiles");
        _files.Delete(p.User.ProfileImageUrl);
        p.User.ProfileImageUrl = url;
        await _db.SaveChangesAsync();
        return Ok(new { url });
    }

    [Authorize(Roles = "Craftsman")]
    [HttpPost("portfolio")]
    public async Task<ActionResult<PortfolioItemDto>> AddPortfolioItem(IFormFile file, [FromForm] string? title, [FromForm] string? description)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        var url = await _files.SaveImageAsync(file, "portfolio");
        var item = new PortfolioItem { CraftsmanProfileId = p.Id, ImageUrl = url, Title = title?.Trim(), Description = description?.Trim() };
        _db.PortfolioItems.Add(item);
        await _db.SaveChangesAsync();
        return Ok(new PortfolioItemDto(item.Id, item.Title, item.Description, item.ImageUrl, item.CreatedAt));
    }

    [Authorize(Roles = "Craftsman")]
    [HttpPut("portfolio/{itemId:int}")]
    public async Task<ActionResult> UpdatePortfolioItem(int itemId, [FromBody] UpdatePortfolioItemRequest req)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        var item = await _db.PortfolioItems.FirstOrDefaultAsync(x => x.Id == itemId && x.CraftsmanProfileId == p.Id);
        if (item == null) return NotFound(new { error = new { code = "not_found", message = "العنصر غير موجود" } });
        item.Title = req.Title?.Trim();
        item.Description = req.Description?.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Craftsman")]
    [HttpDelete("portfolio/{itemId:int}")]
    public async Task<ActionResult> DeletePortfolioItem(int itemId)
    {
        var p = await MyProfile();
        if (p == null) return NotFound(new { error = new { code = "not_found", message = "الملف الحرفي غير موجود" } });
        var item = await _db.PortfolioItems.FirstOrDefaultAsync(x => x.Id == itemId && x.CraftsmanProfileId == p.Id);
        if (item == null) return NotFound(new { error = new { code = "not_found", message = "العنصر غير موجود" } });
        _files.Delete(item.ImageUrl);
        _db.PortfolioItems.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }
    // ---- availability helpers ----
    private static readonly TimeZoneInfo CairoTz = ResolveCairoTz();

    private static TimeZoneInfo ResolveCairoTz()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); }
        catch { return TimeZoneInfo.Utc; }
    }

    private async Task<Dictionary<int, List<TimeOnly>>> LoadBookedTimesToday(List<int> profileIds, DateOnly today)
    {
        var rows = await _db.Bookings.AsNoTracking()
            .Where(b => profileIds.Contains(b.CraftsmanProfileId) && b.PreferredDate == today &&
                        (b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress))
            .Select(b => new { b.CraftsmanProfileId, b.PreferredTime })
            .ToListAsync();
        return rows.GroupBy(r => r.CraftsmanProfileId)
                   .ToDictionary(g => g.Key, g => g.Select(r => r.PreferredTime).ToList());
    }

    private static bool ComputeAvailableToday(CraftsmanProfile c, DateOnly today, TimeOnly now, Dictionary<int, List<TimeOnly>> booked)
    {
        if (c.UnavailableDates.Any(u => u.Date == today)) return false;
        var times = booked.TryGetValue(c.Id, out var t) ? t : new List<TimeOnly>();
        int dow = (int)today.DayOfWeek;
        return c.Availability.Any(a => a.DayOfWeek == dow && a.IsAvailable && a.EndTime > now
            && !times.Any(t => t >= a.StartTime && t < a.EndTime));
    }
}

public record UpdatePortfolioItemRequest(string? Title, string? Description);
