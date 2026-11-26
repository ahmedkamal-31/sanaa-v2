using Microsoft.AspNetCore.Identity;

namespace Sanaa.Api.Models;

public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDemo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public CraftsmanProfile? CraftsmanProfile { get; set; }
}
