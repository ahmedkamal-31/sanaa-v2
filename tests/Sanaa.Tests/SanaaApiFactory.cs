using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Sanaa.Tests;

public class SanaaApiFactory : WebApplicationFactory<Program>
{
    private static readonly string DbPath = Path.Combine(Path.GetTempPath(), $"sanaa-test-{Guid.NewGuid():N}.db");

    static SanaaApiFactory()
    {
        // Minimal-hosting ordering: Program.cs reads builder.Configuration before
        // ConfigureWebHost callbacks run, so override via environment variables.
        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", $"Data Source={DbPath}");
        Environment.SetEnvironmentVariable("Jwt__Key", "TEST-secret-key-for-integration-tests-0123456789");
        Environment.SetEnvironmentVariable("RateLimit__PermitLimit", "100000");
        Environment.SetEnvironmentVariable("Seed__Enabled", "true");
        Environment.SetEnvironmentVariable("Seed__AdminEmail", "admin@sanaa.local");
        Environment.SetEnvironmentVariable("Seed__AdminPassword", "Sanaa@Admin2026");
        Environment.SetEnvironmentVariable("Seed__DemoPassword", "Sanaa@Demo2026");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { if (File.Exists(DbPath)) File.Delete(DbPath); } catch { }
    }
}
