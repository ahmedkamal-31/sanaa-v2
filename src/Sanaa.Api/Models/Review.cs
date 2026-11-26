namespace Sanaa.Api.Models;

public class Review
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int CustomerId { get; set; }
    public ApplicationUser Customer { get; set; } = null!;
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
