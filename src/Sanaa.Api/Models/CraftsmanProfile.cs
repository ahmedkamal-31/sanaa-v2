namespace Sanaa.Api.Models;

public class CraftsmanProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public string Profession { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Skills { get; set; }
    public int ExperienceYears { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public int ServiceRadiusKm { get; set; } = 10;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<CraftsmanCategory> Categories { get; set; } = new List<CraftsmanCategory>();
    public ICollection<PortfolioItem> Portfolio { get; set; } = new List<PortfolioItem>();
    public ICollection<CraftsmanAvailability> Availability { get; set; } = new List<CraftsmanAvailability>();
    public ICollection<UnavailableDate> UnavailableDates { get; set; } = new List<UnavailableDate>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
