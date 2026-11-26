namespace Sanaa.Api.Models;

public class PortfolioItem
{
    public int Id { get; set; }
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
