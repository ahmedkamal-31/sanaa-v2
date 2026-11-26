namespace Sanaa.Api.Models;

public enum BookingStatus { Pending, Accepted, Rejected, Confirmed, InProgress, Completed, Cancelled }
public enum ApprovalStatus { Pending, Approved, Rejected }
public enum NotificationType { BookingRequest, BookingAccepted, BookingRejected, BookingConfirmed, BookingStarted, BookingCompleted, BookingCancelled, NewMessage, NewReview, AccountApproved, AccountRejected, Reminder, General }
public enum ReportTargetType { Craftsman, Review }
public enum ReportStatus { Open, Resolved, Dismissed }
