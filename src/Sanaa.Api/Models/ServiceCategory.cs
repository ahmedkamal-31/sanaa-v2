namespace Sanaa.Api.Models;

public class ServiceCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ICollection<CraftsmanCategory> Craftsmen { get; set; } = new List<CraftsmanCategory>();
}
