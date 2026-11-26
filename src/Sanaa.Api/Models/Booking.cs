namespace Sanaa.Api.Models;

public class Booking
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public ApplicationUser Customer { get; set; } = null!;
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public int ServiceCategoryId { get; set; }
    public ServiceCategory ServiceCategory { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public DateOnly PreferredDate { get; set; }
    public TimeOnly PreferredTime { get; set; }
    public string ServiceAddress { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public string? CancelledByRole { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool ReminderSent { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Review? Review { get; set; }
    public ICollection<BookingAttachment> Attachments { get; set; } = new List<BookingAttachment>();
}

public class BookingAttachment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
