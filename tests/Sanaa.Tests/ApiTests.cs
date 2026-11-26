using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Sanaa.Tests;

[Collection("SanaaApi")]
public class ApiTests
{
    private readonly HttpClient _client;
    private readonly SanaaApiFactory _factory;
    private static readonly JsonSerializerOptions J = new() { PropertyNameCaseInsensitive = true };
    private static int _seq;

    public ApiTests(SanaaApiFactory factory) { _factory = factory; _client = factory.CreateClient(); }

    private static string UniqueEmail() => $"user{Interlocked.Increment(ref _seq)}@test.dev";

    private async Task<string> RegisterCustomer(string email)
    {
        var r = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "عميل اختبار", email, password = "Test@123", phone = "01000000001" });
        if (r.StatusCode != HttpStatusCode.OK) throw new Exception("register failed: " + await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("token").GetString()!;
    }

    private async Task<(string token, int profileId)> RegisterCraftsman(string email)
    {
        var r = await _client.PostAsJsonAsync("/api/auth/register-craftsman",
            new { fullName = "حرفي اختبار", email, password = "Test@123", phone = "01000000002",
                  profession = "كهربائي", categoryIds = new[] { 1 }, city = "القاهرة", area = "التجمع",
                  experienceYears = 3, description = "اختبار" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<JsonElement>(J);
        return (body.GetProperty("token").GetString()!,
                body.GetProperty("user").GetProperty("craftsmanProfileId").GetInt32());
    }

    private async Task<string> LoginAdmin()
    {
        var r = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@sanaa.local", password = "Sanaa@Admin2026" });
        if (r.StatusCode != HttpStatusCode.OK) throw new Exception("register failed: " + await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("token").GetString()!;
    }

    private HttpClient Authed(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return _client;
    }

    private static Task<int> BookingId(JsonElement el) => Task.FromResult(el.GetProperty("id").GetInt32());

    [Fact]
    public async Task Register_Then_Me_Returns_User()
    {
        var token = await RegisterCustomer(UniqueEmail());
        var me = await Authed(token).GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadFromJsonAsync<JsonElement>(J);
        Assert.Equal("Customer", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var email = UniqueEmail();
        await RegisterCustomer(email);
        var r = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-pass" });
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Customer_Cannot_Access_Admin_Or_Craftsman_Endpoints()
    {
        var token = await RegisterCustomer(UniqueEmail());
        Assert.Equal(HttpStatusCode.Forbidden, (await Authed(token).GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Authed(token).PutAsJsonAsync("/api/craftsmen/profile", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/bookings/my")).StatusCode);
    }

    [Fact]
    public async Task Craftsman_Hidden_Until_Admin_Approval()
    {
        var (_, profileId) = await RegisterCraftsman(UniqueEmail());
        var searchBefore = await _client.GetAsync("/api/craftsmen?q=اختبار&pageSize=50");
        var before = await searchBefore.Content.ReadFromJsonAsync<JsonElement>(J);
        Assert.DoesNotContain(before.GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetInt32() == profileId);

        var admin = Authed(await LoginAdmin());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null)).StatusCode);

        var searchAfter = await _client.GetAsync("/api/craftsmen?pageSize=100");
        var after = await searchAfter.Content.ReadFromJsonAsync<JsonElement>(J);
        Assert.Contains(after.GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetInt32() == profileId);
    }

    [Fact]
    public async Task Full_Booking_Lifecycle_With_Reviews()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        var (craftsmanToken, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);

        var date = DateTime.UtcNow.Date.AddDays(2).ToString("yyyy-MM-dd");
        var create = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "عمل اختباري كامل",
                  preferredDate = date, preferredTime = "10:00", serviceAddress = "عنوان اختبار ١٢٣" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var bookingId = await BookingId(await create.Content.ReadFromJsonAsync<JsonElement>(J));

        // Invalid transition: Pending -> Completed
        Assert.Equal(HttpStatusCode.BadRequest, (await Authed(craftsmanToken).PutAsync($"/api/bookings/{bookingId}/complete", null)).StatusCode);
        // Customer cannot accept own booking
        Assert.Equal(HttpStatusCode.Forbidden, (await Authed(customer).PutAsync($"/api/bookings/{bookingId}/accept", null)).StatusCode);

        foreach (var step in new[] { "accept", "confirm", "start", "complete" })
            Assert.Equal(HttpStatusCode.OK, (await Authed(craftsmanToken).PutAsync($"/api/bookings/{bookingId}/{step}", null)).StatusCode);

        // Duplicate review guard + valid review
        var review = await Authed(customer).PostAsJsonAsync("/api/reviews", new { bookingId, rating = 5, comment = "ممتاز" });
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Authed(customer).PostAsJsonAsync("/api/reviews", new { bookingId, rating = 4 })).StatusCode);

        var profile = await (await _client.GetAsync($"/api/craftsmen/{profileId}")).Content.ReadFromJsonAsync<JsonElement>(J);
        Assert.Equal(5.0, profile.GetProperty("averageRating").GetDouble());
        Assert.Equal(1, profile.GetProperty("reviewCount").GetInt32());
    }

    [Fact]
    public async Task Review_Requires_Completed_Booking()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        var (craftsmanToken, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);
        var date = DateTime.UtcNow.Date.AddDays(2).ToString("yyyy-MM-dd");
        var create = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "اختبار تقييم مبكر",
                  preferredDate = date, preferredTime = "11:00", serviceAddress = "عنوان" });
        var bookingId = await BookingId(await create.Content.ReadFromJsonAsync<JsonElement>(J));
        Assert.Equal(HttpStatusCode.BadRequest, (await Authed(customer).PostAsJsonAsync("/api/reviews", new { bookingId, rating = 5 })).StatusCode);
    }

    [Fact]
    public async Task Booking_Outside_Availability_Rejected()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        var (craftsmanToken, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);

        var date = DateTime.UtcNow.Date.AddDays(3);
        var put = await Authed(craftsmanToken).PutAsJsonAsync("/api/craftsmen/availability",
            new { slots = new[] { new { dayOfWeek = (int)date.DayOfWeek, startTime = "09:00", endTime = "10:00" } } });
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var outside = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "خارج المواعيد",
                  preferredDate = date.ToString("yyyy-MM-dd"), preferredTime = "15:00", serviceAddress = "عنوان" });
        Assert.Equal(HttpStatusCode.BadRequest, outside.StatusCode);

        var inside = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "داخل المواعيد",
                  preferredDate = date.ToString("yyyy-MM-dd"), preferredTime = "09:30", serviceAddress = "عنوان" });
        Assert.Equal(HttpStatusCode.Created, inside.StatusCode);
    }

    [Fact]
    public async Task Conversation_Access_Control()
    {
        var c1 = await RegisterCustomer(UniqueEmail());
        var c2 = await RegisterCustomer(UniqueEmail());
        var (_, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);

        var conv = await Authed(c1).PostAsJsonAsync("/api/conversations", new { craftsmanProfileId = profileId });
        Assert.Equal(HttpStatusCode.Created, conv.StatusCode);
        var convId = (await conv.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await Authed(c1).PostAsJsonAsync($"/api/conversations/{convId}/messages", new { content = "مرحباً" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Authed(c2).GetAsync($"/api/conversations/{convId}/messages")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Authed(c2).PostAsJsonAsync($"/api/conversations/{convId}/messages", new { content = "تطفل" })).StatusCode);
    }

    [Fact]
    public async Task Cancellation_By_Customer_And_State_Guard()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        var (_, profileId) = await RegisterCraftsman(UniqueEmail());
        var admin = Authed(await LoginAdmin());
        await admin.PutAsync($"/api/admin/craftsmen/{profileId}/approve", null);
        var date = DateTime.UtcNow.Date.AddDays(2).ToString("yyyy-MM-dd");
        var create = await Authed(customer).PostAsJsonAsync("/api/bookings",
            new { craftsmanProfileId = profileId, serviceCategoryId = 1, description = "اختبار إلغاء",
                  preferredDate = date, preferredTime = "12:00", serviceAddress = "عنوان" });
        var bookingId = await BookingId(await create.Content.ReadFromJsonAsync<JsonElement>(J));

        Assert.Equal(HttpStatusCode.OK, (await Authed(customer).PutAsJsonAsync($"/api/bookings/{bookingId}/cancel", new { reason = "ظرف طارئ" })).StatusCode);
        // cancelled is terminal
        Assert.Equal(HttpStatusCode.BadRequest, (await Authed(customer).PutAsJsonAsync($"/api/bookings/{bookingId}/cancel", new { })).StatusCode);
    }
}
