using System.ComponentModel.DataAnnotations;

namespace Sanaa.Api.Models;

public class Report
{
    public int Id { get; set; }
    public int ReporterUserId { get; set; }
    public ApplicationUser Reporter { get; set; } = null!;
    public ReportTargetType TargetType { get; set; }
    public int? CraftsmanProfileId { get; set; }
    public CraftsmanProfile? CraftsmanProfile { get; set; }
    public int? ReviewId { get; set; }
    public Review? Review { get; set; }
    [MaxLength(500)]
    public string Reason { get; set; } = "";
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public int? ResolvedByAdminId { get; set; }
    [MaxLength(500)]
    public string? ResolutionNote { get; set; }
}
