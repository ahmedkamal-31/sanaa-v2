using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Sanaa.Tests;

[Collection("SanaaApi")]
public class ReportTests
{
    private readonly HttpClient _client;
    private static int _seq;
    private static readonly JsonSerializerOptions J = new(JsonSerializerDefaults.Web);
    public ReportTests(SanaaApiFactory factory) { _client = factory.CreateClient(); }
    private static string UniqueEmail() => $"rep{Interlocked.Increment(ref _seq)}@test.dev";

    private async Task<string> RegisterCustomer(string email)
    {
        var r = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "عميل بلاغات", email, password = "Test@123", phone = "01000000007" });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("token").GetString()!;
    }

    private async Task<(string token, int profileId)> RegisterCraftsman(string email)
    {
        var r = await _client.PostAsJsonAsync("/api/auth/register-craftsman",
            new { fullName = "حرفي بلاغات", email, password = "Test@123", phone = "01000000008",
                  profession = "سباك", categoryIds = new[] { 1 }, city = "القاهرة", area = "مدينتي",
                  experienceYears = 2, description = "اختبار" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<JsonElement>(J);
        return (body.GetProperty("token").GetString()!,
                body.GetProperty("user").GetProperty("craftsmanProfileId").GetInt32());
    }

    private async Task<string> LoginAdmin()
    {
        var r = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@sanaa.local", password = "Sanaa@Admin2026" });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("token").GetString()!;
    }

    private HttpClient Authed(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return _client;
    }

    private async Task<(string customer, string craftsmanToken, int profileId, int bookingId)> CompletedBooking()
    {
        var (craftsmanToken, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);
        var customer = await RegisterCustomer(UniqueEmail());
        var create = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "إصلاح تسريب",
                  preferredDate = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"), preferredTime = "10:00", serviceAddress = "عنوان اختبار" });
        var bookingId = (await create.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("id").GetInt32();
        foreach (var step in new[] { "accept", "confirm", "start", "complete" })
            Assert.Equal(HttpStatusCode.OK, (await Authed(craftsmanToken).PutAsync($"/api/bookings/{bookingId}/{step}", null)).StatusCode);
        return (customer, craftsmanToken, profileId, bookingId);
    }

    [Fact]
    public async Task Health_Endpoint_Returns_Ok()
    {
        var r = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<JsonElement>(J);
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("ok", body.GetProperty("database").GetString());
    }

    [Fact]
    public async Task Report_Craftsman_Flow_With_Abuse_Guards()
    {
        var (craftsmanToken, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);
        var customer = await RegisterCustomer(UniqueEmail());

        // anonymous cannot report
        _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await _client.PostAsJsonAsync("/api/reports", new { targetType = "Craftsman", craftsmanProfileId = profileId, reason = "سوء تعامل" })).StatusCode);

        // craftsman cannot report himself
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Authed(craftsmanToken).PostAsJsonAsync("/api/reports", new { targetType = "Craftsman", craftsmanProfileId = profileId, reason = "محاولة" })).StatusCode);

        // customer reports once, second time is a conflict
        var ok = await Authed(customer).PostAsJsonAsync("/api/reports", new { targetType = "Craftsman", craftsmanProfileId = profileId, reason = "تأخر عن الموعد" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await Authed(customer).PostAsJsonAsync("/api/reports", new { targetType = "Craftsman", craftsmanProfileId = profileId, reason = "محاولة مكررة" })).StatusCode);

        // non-admin cannot read the queue
        Assert.Equal(HttpStatusCode.Forbidden, (await Authed(customer).GetAsync("/api/admin/reports")).StatusCode);

        // admin sees it and resolves it; second resolve is refused
        var list = await Authed(await LoginAdmin()).GetAsync("/api/admin/reports?status=Open&pageSize=50");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var data = await list.Content.ReadFromJsonAsync<JsonElement>(J);
        var items = data.GetProperty("items");
        Assert.True(items.GetArrayLength() >= 1);
        var reportId = items.EnumerateArray().First(x => x.GetProperty("craftsmanProfileId").GetInt32() == profileId).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await Authed(await LoginAdmin()).PutAsJsonAsync($"/api/admin/reports/{reportId}/resolve", new { note = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Authed(await LoginAdmin()).PutAsJsonAsync($"/api/admin/reports/{reportId}/resolve", new { note = (string?)null })).StatusCode);
    }

    [Fact]
    public async Task Report_Review_Flow()
    {
        var (customer, craftsmanToken, profileId, bookingId) = await CompletedBooking();
        var review = await Authed(customer).PostAsJsonAsync("/api/reviews", new { bookingId, rating = 2, comment = "خدمة سيئة للاختبار" });
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        var reviewId = (await review.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("id").GetInt32();

        // reviewer cannot report own review
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Authed(customer).PostAsJsonAsync("/api/reports", new { targetType = "Review", reviewId, reason = "محاولة" })).StatusCode);

        // craftsman reports the review
        Assert.Equal(HttpStatusCode.OK,
            (await Authed(craftsmanToken).PostAsJsonAsync("/api/reports", new { targetType = "Review", reviewId, reason = "تقييم غير منصف" })).StatusCode);

        // admin dismisses it
        var list = await Authed(await LoginAdmin()).GetAsync("/api/admin/reports?status=Open&pageSize=50");
        var items = (await list.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("items");
        var reportId = items.EnumerateArray().First(x => x.GetProperty("reviewId").GetInt32() == reviewId).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await Authed(await LoginAdmin()).PutAsJsonAsync($"/api/admin/reports/{reportId}/dismiss", new { note = (string?)null })).StatusCode);
    }
}
