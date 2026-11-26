using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Models;

namespace Sanaa.Api.Services;

// Sends an appointment reminder to both parties for bookings happening today or
// tomorrow (Africa/Cairo) that are Accepted/Confirmed/InProgress and not yet reminded.
public class ReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReminderService> _log;
    public ReminderService(IServiceScopeFactory scopes, ILogger<ReminderService> log) { _scopes = scopes; _log = log; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await SendReminders(stoppingToken); }
            catch (Exception ex) { _log.LogWarning(ex, "reminder sweep failed"); }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    public async Task<int> SendReminders(CancellationToken ct = default)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<NotificationService>();

        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); } catch { tz = TimeZoneInfo.Utc; }
        var nowCairo = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        var today = DateOnly.FromDateTime(nowCairo);
        var tomorrow = today.AddDays(1);

        var due = await db.Bookings
            .Include(b => b.CraftsmanProfile).ThenInclude(c => c.User)
            .Where(b => !b.ReminderSent &&
                        (b.PreferredDate == today || b.PreferredDate == tomorrow) &&
                        (b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress))
            .ToListAsync(ct);

        foreach (var b in due)
        {
            var when = b.PreferredDate == today ? $"اليوم {b.PreferredTime:HH:mm}" : $"غداً {b.PreferredTime:HH:mm}";
            await notifications.NotifyAsync(b.CustomerId, "تذكير بموعد الخدمة",
                $"لديك موعد خدمة {when} لدى {b.CraftsmanProfile.User.FullName}", NotificationType.Reminder, b.Id.ToString());
            await notifications.NotifyAsync(b.CraftsmanProfile.UserId, "تذكير بموعد الخدمة",
                $"لديك موعد خدمة {when} مع العميل (حجز #{b.Id})", NotificationType.Reminder, b.Id.ToString());
            b.ReminderSent = true;
        }
        if (due.Count > 0) await db.SaveChangesAsync(ct);
        return due.Count;
    }
}
