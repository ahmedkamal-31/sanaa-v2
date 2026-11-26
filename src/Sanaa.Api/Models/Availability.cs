namespace Sanaa.Api.Models;

public class CraftsmanAvailability
{
    public int Id { get; set; }
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public int DayOfWeek { get; set; } // 0 = Sunday .. 6 = Saturday
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsAvailable { get; set; } = true;
}

public class UnavailableDate
{
    public int Id { get; set; }
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string? Reason { get; set; }
}
