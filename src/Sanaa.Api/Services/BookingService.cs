using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;

namespace Sanaa.Api.Services;

public class BookingException : Exception
{
    public string Code { get; }
    public BookingException(string code, string message) : base(message) => Code = code;
}

public class BookingService
{
    private readonly ApplicationDbContext _db;
    private readonly NotificationService _notifications;
    public BookingService(ApplicationDbContext db, NotificationService notifications)
    { _db = db; _notifications = notifications; }

    // Allowed transitions: status -> action -> roles allowed
    private static readonly Dictionary<BookingStatus, HashSet<BookingStatus>> Allowed = new()
    {
        [BookingStatus.Pending] = new() { BookingStatus.Accepted, BookingStatus.Rejected, BookingStatus.Cancelled },
        [BookingStatus.Accepted] = new() { BookingStatus.Confirmed, BookingStatus.Cancelled },
        [BookingStatus.Confirmed] = new() { BookingStatus.InProgress, BookingStatus.Cancelled },
        [BookingStatus.InProgress] = new() { BookingStatus.Completed, BookingStatus.Cancelled },
    };

    public async Task<Booking> CreateAsync(int customerId, CreateBookingRequest req)
    {
        if (!TimeOnly.TryParse(req.PreferredTime, out var time))
            throw new BookingException("invalid_time", "وقت الحجز غير صالح");
        if (req.PreferredDate < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            throw new BookingException("past_date", "لا يمكن الحجز في تاريخ سابق");

        var craftsman = await _db.CraftsmanProfiles
            .Include(c => c.User)
            .Include(c => c.Categories)
            .Include(c => c.Availability)
            .Include(c => c.UnavailableDates)
            .FirstOrDefaultAsync(c => c.Id == req.CraftsmanProfileId)
            ?? throw new BookingException("craftsman_not_found", "الحرفي غير موجود");

        if (craftsman.ApprovalStatus != ApprovalStatus.Approved || !craftsman.User.IsActive)
            throw new BookingException("craftsman_unavailable", "هذا الحرفي غير متاح للحجز حالياً");
        if (craftsman.UserId == customerId)
            throw new BookingException("self_booking", "لا يمكنك الحجز لدى نفسك");
        if (!craftsman.Categories.Any(c => c.ServiceCategoryId == req.ServiceCategoryId))
            throw new BookingException("invalid_category", "هذه الخدمة غير متاحة لدى هذا الحرفي");

        // Availability: day-of-week window + unavailable dates
        int dow = (int)req.PreferredDate.DayOfWeek;
        var daySlots = craftsman.Availability.Where(a => a.DayOfWeek == dow && a.IsAvailable).ToList();
        if (daySlots.Count > 0 && !daySlots.Any(a => a.StartTime <= time && time < a.EndTime))
            throw new BookingException("outside_hours", "الوقت المختار خارج مواعيد عمل الحرفي");
        if (craftsman.UnavailableDates.Any(u => u.Date == req.PreferredDate))
            throw new BookingException("date_unavailable", "الحرفي غير متاح في هذا التاريخ");

        // Duplicate: this customer already has an active booking with this craftsman at this slot
        bool duplicate = await _db.Bookings.AnyAsync(b =>
            b.CustomerId == customerId &&
            b.CraftsmanProfileId == craftsman.Id &&
            b.PreferredDate == req.PreferredDate &&
            b.PreferredTime == time &&
            (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Accepted ||
             b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress));
        if (duplicate)
            throw new BookingException("duplicate_booking", "لديك حجز قائم بالفعل مع هذا الحرفي في نفس الموعد");

        // Conflict: active booking for same craftsman at same date+time
        bool conflict = await _db.Bookings.AnyAsync(b =>
            b.CraftsmanProfileId == craftsman.Id &&
            b.PreferredDate == req.PreferredDate &&
            b.PreferredTime == time &&
            (b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress));
        if (conflict)
            throw new BookingException("slot_conflict", "يوجد حجز آخر في نفس الموعد، اختر وقتاً مختلفاً");

        var categoryExists = await _db.ServiceCategories.AnyAsync(c => c.Id == req.ServiceCategoryId && c.IsActive);
        if (!categoryExists) throw new BookingException("invalid_category", "تصنيف الخدمة غير موجود");

        var booking = new Booking
        {
            CustomerId = customerId,
            CraftsmanProfileId = craftsman.Id,
            ServiceCategoryId = req.ServiceCategoryId,
            Description = req.Description.Trim(),
            PreferredDate = req.PreferredDate,
            PreferredTime = time,
            ServiceAddress = req.ServiceAddress.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            Status = BookingStatus.Pending,
        };
        _db.Bookings.Add(booking);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Unique filtered index caught a concurrent duplicate for the same slot
            throw new BookingException("duplicate_booking", "لديك حجز قائم بالفعل مع هذا الحرفي في نفس الموعد");
        }

        await _notifications.NotifyAsync(craftsman.UserId, "طلب حجز جديد",
            "لديك طلب حجز جديد بانتظار الرد", NotificationType.BookingRequest, booking.Id.ToString());
        return booking;
    }

    public async Task<Booking> TransitionAsync(int bookingId, BookingStatus target, int userId, string role, string? reason = null)
    {
        var booking = await _db.Bookings
            .Include(b => b.CraftsmanProfile).ThenInclude(c => c.User)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == bookingId)
            ?? throw new BookingException("not_found", "الحجز غير موجود");

        bool isCustomer = booking.CustomerId == userId;
        bool isCraftsman = booking.CraftsmanProfile.UserId == userId;
        if (role != "Admin" && !isCustomer && !isCraftsman)
            throw new BookingException("forbidden", "غير مصرح لك بالتعديل على هذا الحجز");

        if (!Allowed.TryGetValue(booking.Status, out var targets) || !targets.Contains(target))
            throw new BookingException("invalid_transition", $"لا يمكن نقل الحجز من «{booking.Status}» إلى «{target}»");

        // Role/action authorization
        switch (target)
        {
            case BookingStatus.Accepted:
            case BookingStatus.Rejected:
            case BookingStatus.Confirmed:
                if (!isCraftsman) throw new BookingException("forbidden", "هذا الإجراء خاص بالحرفي");
                break;
            case BookingStatus.InProgress:
            case BookingStatus.Completed:
                if (!isCraftsman) throw new BookingException("forbidden", "هذا الإجراء خاص بالحرفي");
                break;
            case BookingStatus.Cancelled:
                if (!isCustomer && !isCraftsman) throw new BookingException("forbidden", "غير مصرح بالإلغاء");
                break;
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        booking.Status = target;
        booking.UpdatedAt = DateTime.UtcNow;
        switch (target)
        {
            case BookingStatus.Rejected: booking.RejectionReason = reason?.Trim(); break;
            case BookingStatus.Cancelled:
                booking.CancellationReason = reason?.Trim();
                booking.CancelledByRole = isCustomer ? "Customer" : "Craftsman";
                break;
            case BookingStatus.Completed: booking.CompletedAt = DateTime.UtcNow; break;
        }
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        // Notifications
        var (customerMsg, craftsmanMsg, type) = target switch
        {
            BookingStatus.Accepted => ("تم قبول طلب الحجز", null, NotificationType.BookingAccepted),
            BookingStatus.Rejected => ("تم رفض طلب الحجز" + (string.IsNullOrEmpty(reason) ? "" : $": {reason}"), null, NotificationType.BookingRejected),
            BookingStatus.Confirmed => ("تم تأكيد موعد الحجز", null, NotificationType.BookingConfirmed),
            BookingStatus.InProgress => (null, "بدأ تنفيذ العمل", NotificationType.BookingStarted),
            BookingStatus.Completed => ("تم إنهاء العمل، يمكنك الآن تقييم الخدمة", "أتممت العمل بنجاح", NotificationType.BookingCompleted),
            BookingStatus.Cancelled => (isCraftsman ? "قام الحرفي بإلغاء الحجز" : null, isCustomer ? "قام العميل بإلغاء الحجز" : null, NotificationType.BookingCancelled),
            _ => (null, null, NotificationType.General)
        };
        if (customerMsg != null)
            await _notifications.NotifyAsync(booking.CustomerId, "تحديث الحجز", customerMsg, type, booking.Id.ToString());
        if (craftsmanMsg != null)
            await _notifications.NotifyAsync(booking.CraftsmanProfile.UserId, "تحديث الحجز", craftsmanMsg, type, booking.Id.ToString());

        return booking;
    }
}
