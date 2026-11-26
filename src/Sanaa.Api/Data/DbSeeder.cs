using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Models;

namespace Sanaa.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();

        foreach (var role in new[] { "Admin", "Customer", "Craftsman" })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<int>(role));

        // Admin (development only - credentials come from configuration/environment)
        var adminEmail = config["Seed:AdminEmail"] ?? "admin@sanaa.local";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = "مدير المنصة", EmailConfirmed = true };
            await userManager.CreateAsync(admin, config["Seed:AdminPassword"] ?? throw new InvalidOperationException("Seed:AdminPassword missing"));
            await userManager.AddToRoleAsync(admin, "Admin");
        }

        // Categories
        if (!await db.ServiceCategories.AnyAsync())
        {
            db.ServiceCategories.AddRange(
                new ServiceCategory { Name = "كهربائي", Description = "تركيب وصيانة الأعمال الكهربائية", Icon = "electrical" },
                new ServiceCategory { Name = "سباك", Description = "أعمال السباكة والمواسير", Icon = "plumbing" },
                new ServiceCategory { Name = "نجار", Description = "أعمال النجارة والأثاث", Icon = "carpentry" },
                new ServiceCategory { Name = "دهان", Description = "الدهانات والتشطيبات", Icon = "painting" },
                new ServiceCategory { Name = "فني تكييف", Description = "تركيب وصيانة التكييفات", Icon = "cooling" },
                new ServiceCategory { Name = "إصلاح أجهزة منزلية", Description = "صيانة الغسالات والثلاجات والأجهزة", Icon = "appliances" },
                new ServiceCategory { Name = "صيانة عامة", Description = "أعمال الصيانة المتنوعة", Icon = "maintenance" });
            await db.SaveChangesAsync();
        }

        if (await db.CraftsmanProfiles.AnyAsync()) return; // demo data already seeded

        var demoPassword = config["Seed:DemoPassword"] ?? throw new InvalidOperationException("Seed:DemoPassword missing");
        var cats = await db.ServiceCategories.ToListAsync();
        var rng = new Random(7);

        var demoCraftsmen = new[]
        {
            ("محمد عبد الله", "كهربائي", "القاهرة", "المعادي", 12, "كهربائي محترف متخصص في تأسيس وصيانة الشقق والمحلات. التزام بالمواعيد وضمان على الشغل.", 30.0444, 31.2357, new[] { 0 }),
            ("أحمد السيد", "سباك", "القاهرة", "مدينة نصر", 8, "سباك خبرة في كشف التسريبات وتأسيس الحمامات والمطابخ بأحدث المعدات.", 30.0511, 31.3467, new[] { 1 }),
            ("محمود حسن", "نجار", "الجيزة", "فيصل", 15, "نجار أثاث وديكور، تفصيل غرف كاملة وإصلاح الأثاث القديم.", 29.9870, 31.2120, new[] { 2 }),
            ("حسن علي", "دهان", "الجيزة", "الهرم", 10, "دهانات داخلية وخارجية، ديكورات ومحارة بجودة عالية.", 30.0085, 31.1908, new[] { 3 }),
            ("كريم فتحي", "فني تكييف", "القاهرة", "شبرا", 7, "تركيب وصيانة جميع أنواع التكييفات، صيانة دورية وتعبئة فريون.", 30.0731, 31.2460, new[] { 4 }),
            ("سامي رمضان", "فني أجهزة منزلية", "أسيوط", "وسط البلد", 9, "إصلاح غسالات وثلاجات وسخانات في المنزل، قطع غيار أصلية.", 27.1809, 31.1837, new[] { 5 }),
            ("طارق إبراهيم", "صيانة عامة", "أسيوط", "الوليدية", 5, "صيانة منزلية شاملة: كهرباء وسباكة خفيفة وأعمال ترميم.", 27.1780, 31.1850, new[] { 6 }),
            ("مصطفى كامل", "كهربائي", "سوهاج", "الشرق", 6, "صيانة أعطال الكهرباء المنزلية وتركيب اللوحات والمفاتيح.", 26.5591, 31.6957, new[] { 0 }),
        };

        var profiles = new List<CraftsmanProfile>();
        int i = 1;
        foreach (var (name, prof, city, area, years, desc, lat, lng, catIdx) in demoCraftsmen)
        {
            var email = $"craftsman{i}@sanaa.local";
            var user = new ApplicationUser { UserName = email, Email = email, FullName = name, PhoneNumber = $"010000000{i:D2}", EmailConfirmed = true, IsDemo = true };
            await userManager.CreateAsync(user, demoPassword);
            await userManager.AddToRoleAsync(user, "Craftsman");

            var profile = new CraftsmanProfile
            {
                UserId = user.Id,
                Profession = prof,
                Description = desc,
                ExperienceYears = years,
                ApprovalStatus = ApprovalStatus.Approved,
                City = city,
                Area = area,
                Latitude = lat,
                Longitude = lng,
                ServiceRadiusKm = 20,
            };
            db.CraftsmanProfiles.Add(profile);
            await db.SaveChangesAsync();
            foreach (var ci in catIdx)
                db.CraftsmanCategories.Add(new CraftsmanCategory { CraftsmanProfileId = profile.Id, ServiceCategoryId = cats[ci].Id });

            // Weekly availability: Sat-Thu 9:00-18:00
            for (int d = 0; d <= 6; d++)
                if (d != 5) // Friday off
                    db.CraftsmanAvailabilities.Add(new CraftsmanAvailability
                    { CraftsmanProfileId = profile.Id, DayOfWeek = d, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(18, 0) });
            await db.SaveChangesAsync();
            profiles.Add(profile);
            i++;
        }

        // Demo customers
        var customers = new List<ApplicationUser>();
        for (int c = 1; c <= 3; c++)
        {
            var email = $"customer{c}@sanaa.local";
            var user = new ApplicationUser { UserName = email, Email = email, FullName = $"عميل تجريبي {c}", PhoneNumber = $"011000000{c:D2}", EmailConfirmed = true, IsDemo = true };
            await userManager.CreateAsync(user, demoPassword);
            await userManager.AddToRoleAsync(user, "Customer");
            customers.Add(user);
        }

        // Completed bookings + reviews so ratings are real (development seed)
        var bookingSpecs = new[]
        {
            (0, 0, 5, "شغل ممتاز ونظيف والتزام بالمعاد", 20),
            (0, 1, 4, "كويس جداً بس اتأخر شوية عن المعاد", 45),
            (1, 2, 5, "حل المشكلة بسرعة ومحترم", 15),
            (2, 0, 5, "نجار شاطر والغرفة طلعت تحفة", 60),
            (3, 1, 4, "دهانات نضيفة وسعر مناسب", 30),
            (4, 2, 5, "ركب التكييف في نفس اليوم", 10),
            (5, 0, 4, "صلح الغسالة وضمنها شهر", 25),
            (0, 2, 5, "تعامل راقي وشغل مضبوط", 5),
        };
        foreach (var (craftsmanIdx, customerIdx, rating, comment, daysAgo) in bookingSpecs)
        {
            var profile = profiles[craftsmanIdx];
            var catId = profile.Categories.FirstOrDefault()?.ServiceCategoryId ?? cats[0].Id;
            var booking = new Booking
            {
                CustomerId = customers[customerIdx].Id,
                CraftsmanProfileId = profile.Id,
                ServiceCategoryId = catId,
                Description = "حجز تجريبي مكتمل (بيانات تطوير)",
                PreferredDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-daysAgo - 2)),
                PreferredTime = new TimeOnly(10, 0),
                ServiceAddress = "عنوان تجريبي",
                Status = BookingStatus.Completed,
                CreatedAt = DateTime.UtcNow.AddDays(-daysAgo - 3),
                CompletedAt = DateTime.UtcNow.AddDays(-daysAgo - 1),
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
            db.Reviews.Add(new Review
            {
                BookingId = booking.Id,
                CustomerId = customers[customerIdx].Id,
                CraftsmanProfileId = profile.Id,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.UtcNow.AddDays(-daysAgo),
            });
            await db.SaveChangesAsync();
        }

        // Recompute aggregates
        foreach (var profile in profiles)
        {
            var reviews = await db.Reviews.Where(r => r.CraftsmanProfileId == profile.Id && r.IsVisible).ToListAsync();
            profile.ReviewCount = reviews.Count;
            profile.AverageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 0;
        }
        await db.SaveChangesAsync();
    }
}
