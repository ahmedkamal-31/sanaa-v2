export interface PagedResult<T> { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number }
export interface UserDto { id: number; fullName: string; email: string; phone?: string; profileImageUrl?: string; role: string; craftsmanProfileId?: number; approvalStatus?: string; createdAt: string; isDemo: boolean }
export interface CategoryDto { id: number; name: string; description: string; icon: string; craftsmenCount: number }
export interface CategoryBrief { id: number; name: string }
export interface CraftsmanListItem { id: number; fullName: string; profileImageUrl?: string; profession: string; description?: string; averageRating: number; reviewCount: number; experienceYears: number; city: string; area: string; categories: string[]; distanceKm?: number; isAvailableToday: boolean
  isDemo: boolean }
export interface AvailabilitySlot { dayOfWeek: number; startTime: string; endTime: string; isAvailable: boolean }
export interface PortfolioItem { id: number; title?: string; description?: string; imageUrl: string; createdAt: string }
export interface ReviewDto { id: number; bookingId: number; customerName: string; rating: number; comment?: string; createdAt: string; isDemo: boolean }
export interface CraftsmanDetails { id: number; fullName: string; profileImageUrl?: string; profession: string; description?: string; skills?: string; experienceYears: number; averageRating: number; reviewCount: number; city: string; area: string; serviceRadiusKm: number; categories: CategoryBrief[]; portfolio: PortfolioItem[]; availability: AvailabilitySlot[]; unavailableDates: string[]; recentReviews: ReviewDto[]; memberSince: string
  isDemo: boolean }
export interface BookingDto { id: number; customerId: number; customerName: string; customerPhone?: string; craftsmanProfileId: number; craftsmanName: string; craftsmanImage?: string; profession: string; serviceCategoryId: number; categoryName: string; description: string; preferredDate: string; preferredTime: string; serviceAddress: string; status: string; rejectionReason?: string; cancellationReason?: string; hasReview: boolean; attachments: string[]; createdAt: string; completedAt?: string }
export interface ConversationDto { id: number; otherUserId: number; otherName: string; otherImage?: string; otherRole: string; craftsmanProfileId: number; lastMessage?: string; lastMessageAt?: string; unreadCount: number }
export interface MessageDto { id: number; senderId: number; senderName: string; content: string; isRead: boolean; isMine: boolean; createdAt: string }
export interface NotificationDto { id: number; title: string; body: string; type: string; relatedEntityId?: string; isRead: boolean; createdAt: string }
export interface AdminDashboard { totalUsers: number; totalCustomers: number; totalCraftsmen: number; pendingCraftsmen: number; totalBookings: number; pendingBookings: number; completedBookings: number; totalReviews: number; recentUsers: AdminUserRow[]; recentBookings: BookingDto[] }
export interface AdminUserRow { id: number; fullName: string; email: string; role: string; isActive: boolean; createdAt: string; approvalStatus?: string }
export interface AdminCraftsmanRow { id: number; name: string; email: string; profession: string; city: string; area: string; approvalStatus: string; averageRating: number; reviewCount: number; experienceYears: number; createdAt: string }
export interface ReportDto { id: number; targetType: string; craftsmanProfileId?: number; craftsmanName?: string; reviewId?: number; reviewExcerpt?: string; reporterName: string; reason: string; status: string; createdAt: string; resolvedAt?: string; resolutionNote?: string }
