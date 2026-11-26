using System.ComponentModel.DataAnnotations;
using Sanaa.Api.Models;

namespace Sanaa.Api.Dtos;

// ---------- Common ----------
public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
public record ApiError(string Code, string Message);

// ---------- Auth ----------
public record RegisterRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, Phone, StringLength(20, MinimumLength = 6)] string Phone);

public record RegisterCraftsmanRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, Phone, StringLength(20, MinimumLength = 6)] string Phone,
    [Required, StringLength(100)] string Profession,
    [Required, MinLength(1)] List<int> CategoryIds,
    [Required, StringLength(100)] string City,
    [Required, StringLength(100)] string Area,
    [Range(0, 60)] int ExperienceYears,
    [StringLength(2000)] string? Description);

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record AuthResponse(string Token, UserDto User);

public record UserDto(int Id, string FullName, string Email, string? Phone, string? ProfileImageUrl,
    string Role, int? CraftsmanProfileId, string? ApprovalStatus, DateTime CreatedAt, bool IsDemo);

// ---------- Categories ----------
public record CategoryDto(int Id, string Name, string Description, string Icon, int CraftsmenCount);
public record UpsertCategoryRequest([Required, StringLength(100)] string Name, [StringLength(500)] string? Description, [StringLength(50)] string? Icon, bool IsActive = true);

// ---------- Craftsmen ----------
public record CraftsmanListItemDto(int Id, string FullName, string? ProfileImageUrl, string Profession,
    string? Description, double AverageRating, int ReviewCount, int ExperienceYears, string City, string Area,
    List<string> Categories, double? DistanceKm, bool IsAvailableToday, bool IsDemo);

public record CategoryBriefDto(int Id, string Name);

public record CraftsmanDetailsDto(int Id, string FullName, string? ProfileImageUrl, string Profession,
    string? Description, string? Skills, int ExperienceYears, double AverageRating, int ReviewCount,
    string City, string Area, int ServiceRadiusKm, List<CategoryBriefDto> Categories,
    List<PortfolioItemDto> Portfolio, List<AvailabilitySlotDto> Availability, List<DateOnly> UnavailableDates,
    List<ReviewDto> RecentReviews, DateTime MemberSince, bool IsDemo);

public record UpdateCraftsmanProfileRequest(
    [StringLength(100)] string? FullName,
    [StringLength(100)] string? Profession,
    [StringLength(2000)] string? Description,
    [StringLength(1000)] string? Skills,
    [Range(0, 60)] int? ExperienceYears,
    [StringLength(100)] string? City,
    [StringLength(100)] string? Area,
    [Range(1, 200)] int? ServiceRadiusKm,
    double? Latitude, double? Longitude,
    List<int>? CategoryIds,
    [Phone, StringLength(20)] string? Phone);

public record AvailabilitySlotDto([Range(0, 6)] int DayOfWeek, string StartTime, string EndTime, bool IsAvailable = true);
public record SetAvailabilityRequest(List<AvailabilitySlotDto> Slots);
public record UnavailableDateRequest([Required] DateOnly Date, [StringLength(200)] string? Reason);

// ---------- Portfolio ----------
public record PortfolioItemDto(int Id, string? Title, string? Description, string ImageUrl, DateTime CreatedAt);

// ---------- Bookings ----------
public record CreateBookingRequest(
    [Required] int CraftsmanProfileId,
    [Required] int ServiceCategoryId,
    [Required, StringLength(2000, MinimumLength = 5)] string Description,
    [Required] DateOnly PreferredDate,
    [Required] string PreferredTime, // "HH:mm"
    [Required, StringLength(500, MinimumLength = 5)] string ServiceAddress,
    double? Latitude, double? Longitude);

public record BookingDto(int Id, int CustomerId, string CustomerName, string? CustomerPhone,
    int CraftsmanProfileId, string CraftsmanName, string? CraftsmanImage, string Profession,
    int ServiceCategoryId, string CategoryName, string Description, DateOnly PreferredDate, string PreferredTime,
    string ServiceAddress, string Status, string? RejectionReason, string? CancellationReason,
    bool HasReview, List<string> Attachments, DateTime CreatedAt, DateTime? CompletedAt);

public record RejectBookingRequest([StringLength(500)] string? Reason);
public record CancelBookingRequest([StringLength(500)] string? Reason);

// ---------- Reviews ----------
public record CreateReviewRequest([Required] int BookingId, [Range(1, 5)] int Rating, [StringLength(1000)] string? Comment);
public record ReviewDto(int Id, int BookingId, string CustomerName, int Rating, string? Comment, DateTime CreatedAt, bool IsDemo);

// ---------- Messaging ----------
public record CreateConversationRequest([Required] int CraftsmanProfileId);
public record ConversationDto(int Id, int OtherUserId, string OtherName, string? OtherImage, string OtherRole,
    int CraftsmanProfileId, string? LastMessage, DateTime? LastMessageAt, int UnreadCount);
public record MessageDto(int Id, int SenderId, string SenderName, string Content, bool IsRead, bool IsMine, DateTime CreatedAt);
public record SendMessageRequest([Required, StringLength(2000, MinimumLength = 1)] string Content);

// ---------- Notifications ----------
public record NotificationDto(int Id, string Title, string Body, string Type, string? RelatedEntityId, bool IsRead, DateTime CreatedAt);

// ---------- Admin ----------
public record AdminDashboardDto(int TotalUsers, int TotalCustomers, int TotalCraftsmen, int PendingCraftsmen,
    int TotalBookings, int PendingBookings, int CompletedBookings, int TotalReviews,
    List<AdminUserRow> RecentUsers, List<BookingDto> RecentBookings);
public record AdminUserRow(int Id, string FullName, string Email, string Role, bool IsActive, DateTime CreatedAt, string? ApprovalStatus);
public record RejectCraftsmanRequest([StringLength(500)] string? Reason);

public record CreateReportRequest(
    [Required] string TargetType,
    int? CraftsmanProfileId,
    int? ReviewId,
    [Required][StringLength(500, MinimumLength = 3)] string Reason);

public record ReportDto(int Id, string TargetType, int? CraftsmanProfileId, string? CraftsmanName,
    int? ReviewId, string? ReviewExcerpt, string ReporterName, string Reason,
    string Status, DateTime CreatedAt, DateTime? ResolvedAt, string? ResolutionNote);

public record ResolveReportRequest([StringLength(500)] string? Note);
