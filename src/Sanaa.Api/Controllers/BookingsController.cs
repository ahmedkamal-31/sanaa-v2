using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Authorize]
public class BookingsController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly BookingService _service;
    private readonly FileStorageService _files;
    public BookingsController(ApplicationDbContext db, BookingService service, FileStorageService files)
    { _db = db; _service = service; _files = files; }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create(CreateBookingRequest req)
    {
        var booking = await _service.CreateAsync(UserId, req);
        var full = await LoadWithAccess(booking.Id);
        return Created($"/api/bookings/{booking.Id}", ToDto(full!, includePhone: false));
    }

    [HttpGet("my")]
    public async Task<ActionResult<PagedResult<BookingDto>>> My([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
        var query = _db.Bookings.AsNoTracking()
            .Include(b => b.Customer).Include(b => b.CraftsmanProfile).ThenInclude(c => c.User)
            .Include(b => b.ServiceCategory).Include(b => b.Review).Include(b => b.Attachments)
            .AsQueryable();

        if (IsInRole("Craftsman"))
        {
            var profileId = await _db.CraftsmanProfiles.Where(p => p.UserId == UserId).Select(p => p.Id).FirstOrDefaultAsync();
            query = query.Where(b => b.CraftsmanProfileId == profileId);
        }
        else if (IsInRole("Customer"))
        {
            query = query.Where(b => b.CustomerId == UserId);
        }
        // Admin sees all

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var st))
            query = query.Where(b => b.Status == st);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(new PagedResult<BookingDto>(items.Select(b => ToDto(b, IsInRole("Craftsman"))).ToList(),
            page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> Get(int id)
    {
        var b = await LoadWithAccess(id);
        if (b == null) return NotFound(new { error = new { code = "not_found", message = "الحجز غير موجود" } });
        return Ok(ToDto(b, IsInRole("Craftsman") || IsInRole("Admin")));
    }

    [HttpPut("{id:int}/accept")] public Task<ActionResult<BookingDto>> Accept(int id) => Do(id, BookingStatus.Accepted, null);
    [HttpPut("{id:int}/reject")] public Task<ActionResult<BookingDto>> Reject(int id, [FromBody] RejectBookingRequest? req) => Do(id, BookingStatus.Rejected, req?.Reason);
    [HttpPut("{id:int}/confirm")] public Task<ActionResult<BookingDto>> Confirm(int id) => Do(id, BookingStatus.Confirmed, null);
    [HttpPut("{id:int}/start")] public Task<ActionResult<BookingDto>> Start(int id) => Do(id, BookingStatus.InProgress, null);
    [HttpPut("{id:int}/complete")] public Task<ActionResult<BookingDto>> Complete(int id) => Do(id, BookingStatus.Completed, null);
    [HttpPut("{id:int}/cancel")] public Task<ActionResult<BookingDto>> Cancel(int id, [FromBody] CancelBookingRequest? req) => Do(id, BookingStatus.Cancelled, req?.Reason);

    private async Task<ActionResult<BookingDto>> Do(int id, BookingStatus target, string? reason)
    {
        await _service.TransitionAsync(id, target, UserId, UserRole, reason);
        var b = await LoadWithAccess(id);
        return Ok(ToDto(b!, IsInRole("Craftsman")));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("{id:int}/attachments")]
    public async Task<ActionResult> AddAttachment(int id, IFormFile file)
    {
        var b = await _db.Bookings.Include(x => x.Attachments).FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == UserId);
        if (b == null) return NotFound(new { error = new { code = "not_found", message = "الحجز غير موجود" } });
        if (b.Attachments.Count >= 5)
            return BadRequest(new { error = new { code = "too_many", message = "الحد الأقصى 5 صور لكل حجز" } });
        var name = await _files.SavePrivateImageAsync(file);
        var url = $"/api/bookings/{b.Id}/attachments/{name}";
        _db.BookingAttachments.Add(new BookingAttachment { BookingId = b.Id, ImageUrl = url });
        await _db.SaveChangesAsync();
        return Ok(new { url });
    }

    // Booking attachments are private: only the customer, the craftsman on the booking, or an admin may read them
    [Authorize]
    [HttpGet("{id:int}/attachments/{name}")]
    public async Task<ActionResult> GetAttachment(int id, string name)
    {
        var b = await LoadWithAccess(id);
        if (b == null) return NotFound(new { error = new { code = "not_found", message = "الحجز غير موجود" } });
        var att = b.Attachments.FirstOrDefault(a => a.ImageUrl.EndsWith("/" + name));
        if (att == null) return NotFound(new { error = new { code = "not_found", message = "المرفق غير موجود" } });
        var path = _files.GetPrivateAttachmentPath(name);
        if (path == null) return NotFound(new { error = new { code = "not_found", message = "المرفق غير موجود" } });
        var ext = Path.GetExtension(name).ToLowerInvariant();
        var mime = ext is ".png" ? "image/png" : ext is ".webp" ? "image/webp" : "image/jpeg";
        return PhysicalFile(path, mime);
    }

    private async Task<Booking?> LoadWithAccess(int id)
    {
        var b = await _db.Bookings
            .Include(x => x.Customer).Include(x => x.CraftsmanProfile).ThenInclude(c => c.User)
            .Include(x => x.ServiceCategory).Include(x => x.Review).Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (b == null) return null;
        if (!IsInRole("Admin") && b.CustomerId != UserId && b.CraftsmanProfile.UserId != UserId) return null;
        return b;
    }

    internal static BookingDto ToDto(Booking b, bool includePhone) => new(
        b.Id, b.CustomerId, b.Customer.FullName, includePhone ? b.Customer.PhoneNumber : null,
        b.CraftsmanProfileId, b.CraftsmanProfile.User.FullName, b.CraftsmanProfile.User.ProfileImageUrl,
        b.CraftsmanProfile.Profession, b.ServiceCategoryId, b.ServiceCategory.Name,
        b.Description, b.PreferredDate, b.PreferredTime.ToString("HH:mm"), b.ServiceAddress,
        b.Status.ToString(), b.RejectionReason, b.CancellationReason, b.Review != null,
        b.Attachments.Select(a => a.ImageUrl).ToList(), b.CreatedAt, b.CompletedAt);
}
