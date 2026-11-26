using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Sanaa.Api.Models;

namespace Sanaa.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<CraftsmanProfile> CraftsmanProfiles => Set<CraftsmanProfile>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<CraftsmanCategory> CraftsmanCategories => Set<CraftsmanCategory>();
    public DbSet<PortfolioItem> PortfolioItems => Set<PortfolioItem>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingAttachment> BookingAttachments => Set<BookingAttachment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<CraftsmanAvailability> CraftsmanAvailabilities => Set<CraftsmanAvailability>();
    public DbSet<UnavailableDate> UnavailableDates => Set<UnavailableDate>();
    public DbSet<Report> Reports => Set<Report>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // SQLite dev support: store DateOnly/TimeOnly as TEXT/INTEGER-friendly types
        var dateOnlyConverter = new ValueConverter<DateOnly, string>(
            d => d.ToString("yyyy-MM-dd"),
            s => DateOnly.Parse(s));
        var nullableDateOnlyConverter = new ValueConverter<DateOnly?, string?>(
            d => d.HasValue ? d.Value.ToString("yyyy-MM-dd") : null,
            s => s == null ? null : DateOnly.Parse(s));
        var timeOnlyConverter = new ValueConverter<TimeOnly, string>(
            t => t.ToString("HH:mm"),
            s => TimeOnly.Parse(s));

        builder.Entity<CraftsmanProfile>(e =>
        {
            e.HasOne(c => c.User).WithOne(u => u.CraftsmanProfile).HasForeignKey<CraftsmanProfile>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            e.Property(c => c.ApprovalStatus).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(c => c.ApprovalStatus);
            e.HasIndex(c => c.City);
            e.HasIndex(c => c.AverageRating);
        });

        builder.Entity<CraftsmanCategory>().HasKey(cc => new { cc.CraftsmanProfileId, cc.ServiceCategoryId });

        builder.Entity<Booking>(e =>
        {
            e.HasOne(b => b.Customer).WithMany().HasForeignKey(b => b.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.CraftsmanProfile).WithMany(c => c.Bookings).HasForeignKey(b => b.CraftsmanProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.ServiceCategory).WithMany().HasForeignKey(b => b.ServiceCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(b => b.PreferredDate).HasConversion(dateOnlyConverter);
            e.Property(b => b.PreferredTime).HasConversion(timeOnlyConverter);
            e.HasIndex(b => b.CustomerId);
            e.HasIndex(b => new { b.CraftsmanProfileId, b.Status });
            // One active booking per customer per craftsman per slot (works on SQL Server and SQLite)
            e.HasIndex(b => new { b.CustomerId, b.CraftsmanProfileId, b.PreferredDate, b.PreferredTime })
                .IsUnique()
                .HasFilter("[Status] IN ('Pending','Accepted','Confirmed','InProgress')");
        });

        builder.Entity<UnavailableDate>(e =>
        {
            e.Property(u => u.Date).HasConversion(dateOnlyConverter);
            e.HasIndex(u => new { u.CraftsmanProfileId, u.Date }).IsUnique();
        });

        builder.Entity<CraftsmanAvailability>(e =>
        {
            e.Property(a => a.StartTime).HasConversion(timeOnlyConverter);
            e.Property(a => a.EndTime).HasConversion(timeOnlyConverter);
            e.HasIndex(a => new { a.CraftsmanProfileId, a.DayOfWeek });
        });

        builder.Entity<Review>(e =>
        {
            e.HasOne(r => r.Booking).WithOne(b => b.Review).HasForeignKey<Review>(r => r.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Customer).WithMany().HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.CraftsmanProfile).WithMany().HasForeignKey(r => r.CraftsmanProfileId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(r => r.BookingId).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        });

        builder.Entity<Conversation>(e =>
        {
            e.HasOne(c => c.Customer).WithMany().HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.CraftsmanProfile).WithMany().HasForeignKey(c => c.CraftsmanProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.CustomerId, c.CraftsmanProfileId }).IsUnique();
        });

        builder.Entity<Message>(e =>
        {
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => m.ConversationId);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            e.Property(n => n.Type).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(n => new { n.UserId, n.IsRead });
        });

        builder.Entity<BookingAttachment>()
            .HasOne(a => a.Booking).WithMany(b => b.Attachments).HasForeignKey(a => a.BookingId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PortfolioItem>()
            .HasOne(p => p.CraftsmanProfile).WithMany(c => c.Portfolio).HasForeignKey(p => p.CraftsmanProfileId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Report>(e =>
        {
            e.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.CraftsmanProfile).WithMany().HasForeignKey(r => r.CraftsmanProfileId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Review).WithMany().HasForeignKey(r => r.ReviewId).OnDelete(DeleteBehavior.Cascade);
            e.Property(r => r.TargetType).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(r => r.Status);
            // One report per reporter per target (works on SQL Server and SQLite)
            e.HasIndex(r => new { r.ReporterUserId, r.CraftsmanProfileId }).IsUnique().HasFilter("[CraftsmanProfileId] IS NOT NULL");
            e.HasIndex(r => new { r.ReporterUserId, r.ReviewId }).IsUnique().HasFilter("[ReviewId] IS NOT NULL");
        });
    }
}
