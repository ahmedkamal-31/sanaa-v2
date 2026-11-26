using System.Net;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Sanaa.Tests;

[Collection("SanaaApi")]
public class SecurityTests
{
    private readonly HttpClient _client;
    private readonly SanaaApiFactory _factory;
    private static int _seq;
    public SecurityTests(SanaaApiFactory factory) { _factory = factory; _client = factory.CreateClient(); }
    private static string UniqueEmail() => $"sec{Interlocked.Increment(ref _seq)}@test.dev";

    private async Task<string> RegisterCustomer(string email)
    {
        var r = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "عميل اختبار", email, password = "Test@123", phone = "01000000003" });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    private HttpRequestMessage Req(HttpMethod m, string url, string token)
    {
        var r = new HttpRequestMessage(m, url);
        r.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return r;
    }

    private HttpRequestMessage ReqJson(HttpMethod m, string url, string token, object body)
    {
        var r = Req(m, url, token);
        r.Content = JsonContent.Create(body);
        return r;
    }

    private HttpRequestMessage ReqBody(HttpMethod m, string url, string token, HttpContent body)
    {
        var r = Req(m, url, token);
        r.Content = body;
        return r;
    }

    [Fact]
    public async Task Logout_Revokes_Existing_Token()
    {
        var token = await RegisterCustomer(UniqueEmail());
        var ok = await _client.SendAsync(Req(HttpMethod.Get, "/api/auth/me", token));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        var logout = await _client.SendAsync(Req(HttpMethod.Post, "/api/auth/logout", token));
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var after = await _client.SendAsync(Req(HttpMethod.Get, "/api/auth/me", token));
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Suspension_Revokes_Existing_Token()
    {
        var email = UniqueEmail();
        var token = await RegisterCustomer(email);

        // admin suspends the user
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@sanaa.local", password = "Sanaa@Admin2026" });
        var adminToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        var me = await _client.SendAsync(Req(HttpMethod.Get, "/api/auth/me", token));
        var myId = (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var susp = await _client.SendAsync(Req(HttpMethod.Put, $"/api/admin/users/{myId}/suspend", adminToken));
        Assert.Equal(HttpStatusCode.NoContent, susp.StatusCode);

        // old token must stop working immediately
        var after = await _client.SendAsync(Req(HttpMethod.Get, "/api/auth/me", token));
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);

        // and login is refused with the suspension code
        var relogin = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "Test@123" });
        Assert.Equal(HttpStatusCode.Forbidden, relogin.StatusCode);
    }

    [Fact]
    public async Task Duplicate_Booking_Rejected_Including_Parallel()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        var date = DateTime.UtcNow.AddDays(7).ToString("yyyy-MM-dd");
        var payload = new { craftsmanProfileId = 1, serviceCategoryId = 1, description = "اختبار تكرار",
                            preferredDate = date, preferredTime = "10:00", serviceAddress = "عنوان الاختبار 1" };

        var first = await _client.SendAsync(ReqJson(HttpMethod.Post, "/api/bookings", customer, payload));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // exact duplicate (same customer, craftsman, date, time)
        var second = await _client.SendAsync(ReqJson(HttpMethod.Post, "/api/bookings", customer, payload));
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);

        // parallel duplicates: at most one may succeed (serial race protection via unique index)
        var reqs = Enumerable.Range(0, 4).Select(_ =>
            _client.SendAsync(ReqJson(HttpMethod.Post, "/api/bookings", customer, payload))).ToArray();
        var results = await Task.WhenAll(reqs);
        Assert.All(results, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task Customer_Cannot_Upload_Portfolio_Or_Profile_Image()
    {
        var customer = await RegisterCustomer(UniqueEmail());
        // minimal valid PNG (magic bytes)
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0, 0, 0 };
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(png), "file", "x.png");
        var r1 = await _client.SendAsync(ReqBody(HttpMethod.Post, "/api/craftsmen/profile-image", customer, form));
        Assert.Equal(HttpStatusCode.Forbidden, r1.StatusCode);

        var form2 = new MultipartFormDataContent();
        form2.Add(new ByteArrayContent(png), "file", "x.png");
        var r2 = await _client.SendAsync(ReqBody(HttpMethod.Post, "/api/craftsmen/portfolio", customer, form2));
        Assert.Equal(HttpStatusCode.Forbidden, r2.StatusCode);
    }

    [Fact]
    public async Task Appointment_Reminder_Sent_For_Upcoming_Booking()
    {
        // booking tomorrow that is already Accepted should produce reminder notifications for both parties
        var customer = await RegisterCustomer(UniqueEmail());
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = "craftsman2@sanaa.local", password = "Sanaa@Demo2026" });
        var craftTok = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

        var date = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");
        var payload = new { craftsmanProfileId = 2, serviceCategoryId = 2, description = "اختبار التذكير",
                            preferredDate = date, preferredTime = "08:15", serviceAddress = "عنوان الاختبار 3" };
        var create = await _client.SendAsync(ReqJson(HttpMethod.Post, "/api/bookings", customer, payload));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var bookingId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var acc = await _client.SendAsync(Req(HttpMethod.Put, $"/api/bookings/{bookingId}/accept", craftTok));
        Assert.Equal(HttpStatusCode.OK, acc.StatusCode);

        // run one reminder sweep directly
        using var scope = _factory.Services.CreateScope();
        var reminders = new Sanaa.Api.Services.ReminderService(_factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Sanaa.Api.Services.ReminderService>.Instance);
        var sent = await reminders.SendReminders();
        Assert.True(sent >= 1);

        var notifs = await _client.SendAsync(Req(HttpMethod.Get, "/api/notifications", customer));
        var body = await notifs.Content.ReadAsStringAsync();
        Assert.Contains("تذكير بموعد الخدمة", body);

        // second sweep must not duplicate
        var sent2 = await reminders.SendReminders();
        Assert.Equal(0, sent2);
    }

    [Fact]
    public async Task Booking_Attachments_Are_Private()
    {
        // customer books, attaches an image, then access checks on the attachment URL
        var customer = await RegisterCustomer(UniqueEmail());
        var other = await RegisterCustomer(UniqueEmail());
        var date = DateTime.UtcNow.AddDays(9).ToString("yyyy-MM-dd");
        var payload = new { craftsmanProfileId = 2, serviceCategoryId = 2, description = "اختبار خصوصية المرفقات",
                            preferredDate = date, preferredTime = "09:30", serviceAddress = "عنوان الاختبار 2" };
        var create = await _client.SendAsync(ReqJson(HttpMethod.Post, "/api/bookings", customer, payload));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var bookingId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0, 0, 0 };
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(png), "file", "site.png");
        var up = await _client.SendAsync(ReqBody(HttpMethod.Post, $"/api/bookings/{bookingId}/attachments", customer, form));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        var url = (await up.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!;
        Assert.StartsWith($"/api/bookings/{bookingId}/attachments/", url);

        // anonymous: 401
        var anon = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);
        // another customer: 404 (no existence leak)
        var stranger = await _client.SendAsync(Req(HttpMethod.Get, url, other));
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        // owner: 200
        var mine = await _client.SendAsync(Req(HttpMethod.Get, url, customer));
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        // path traversal attempt is rejected
        var trav = await _client.SendAsync(Req(HttpMethod.Get, $"/api/bookings/{bookingId}/attachments/..%2F..%2Fappsettings.json", customer));
        Assert.True(trav.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Upload_Rejects_Non_Image_Content()
    {
        // register a craftsman (pending is fine for this endpoint? use seeded approved craftsman)
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = "craftsman1@sanaa.local", password = "Sanaa@Demo2026" });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("MZ this is not an image")), "file", "evil.png");
        var r = await _client.SendAsync(ReqBody(HttpMethod.Post, "/api/craftsmen/profile-image", token, form));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
