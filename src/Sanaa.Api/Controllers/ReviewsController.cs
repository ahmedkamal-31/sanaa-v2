using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

public class ReviewsController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly NotificationService _notifications;
    public ReviewsController(ApplicationDbContext db, NotificationService notifications)
    { _db = db; _notifications = notifications; }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewRequest req)
    {
        var booking = await _db.Bookings
            .Include(b => b.CraftsmanProfile).ThenInclude(c => c.User)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == req.BookingId && b.CustomerId == UserId);
        if (booking == null)
            return NotFound(new { error = new { code = "not_found", message = "الحجز غير موجود" } });
        if (booking.Status != BookingStatus.Completed)
            return BadRequest(new { error = new { code = "not_completed", message = "لا يمكن التقييم إلا بعد اكتمال الخدمة" } });
        if (booking.Review != null)
            return Conflict(new { error = new { code = "duplicate", message = "تم تقييم هذا الحجز من قبل" } });

        await using var tx = await _db.Database.BeginTransactionAsync();
        var review = new Review
        {
            BookingId = booking.Id,
            CustomerId = UserId,
            CraftsmanProfileId = booking.CraftsmanProfileId,
            Rating = req.Rating,
            Comment = req.Comment?.Trim(),
        };
        _db.Reviews.Add(review);

        var profile = booking.CraftsmanProfile;
        var ratings = await _db.Reviews.Where(r => r.CraftsmanProfileId == profile.Id && r.IsVisible).Select(r => r.Rating).ToListAsync();
        ratings.Add(req.Rating);
        profile.ReviewCount = ratings.Count;
        profile.AverageRating = Math.Round(ratings.Average(), 1);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        await _notifications.NotifyAsync(profile.UserId, "تقييم جديد",
            $"حصلت على تقييم {req.Rating} من 5", NotificationType.NewReview, review.Id.ToString());

        var customer = await _db.Users.FindAsync(UserId);
        return Ok(new ReviewDto(review.Id, review.BookingId, customer?.FullName ?? "", review.Rating, review.Comment, review.CreatedAt, customer?.IsDemo ?? false));
    }

    [HttpGet("craftsman/{craftsmanId:int}")]
    public async Task<ActionResult<PagedResult<ReviewDto>>> ForCraftsman(int craftsmanId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
        var query = _db.Reviews.AsNoTracking().Include(r => r.Customer)
            .Where(r => r.CraftsmanProfileId == craftsmanId && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new ReviewDto(r.Id, r.BookingId, r.Customer.FullName, r.Rating, r.Comment, r.CreatedAt, r.Customer.IsDemo))
            .ToListAsync();
        return Ok(new PagedResult<ReviewDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }
}
