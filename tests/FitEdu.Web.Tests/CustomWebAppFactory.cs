using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FitEdu.Application.DTOs;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Infrastructure.ApiServices;
using FitEdu.Infrastructure.Data;
using FitEdu.Infrastructure.Seeding;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// Boots the real application pipeline against an EF Core InMemory database.
/// Required startup config is supplied as environment variables (Program reads them at
/// build time); the SQL Server DbContext registration is swapped for InMemory; the bulk
/// student seeder hosted service is removed. The Program startup block still seeds the
/// Admin/Student roles, subscription plans and admin user into the InMemory store, so the
/// auth/role prerequisites are met automatically.
/// </summary>
public class CustomWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "web-tests-" + Guid.NewGuid().ToString("N");

    /// <summary>
    /// This factory's own uploads folder (Storage:UploadsPath), so upload tests never write into the real
    /// src/FitEdu.Web/App_Data/Uploads; it is deleted when the factory is disposed.
    /// </summary>
    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), "fitedu-web-uploads-" + Guid.NewGuid().ToString("N"));

    public const string TestPassword = "Test-Pass-1!";

    static CustomWebAppFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-test-signing-key-minimum-32-bytes-1234567890");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "FitEdu.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "FitEdu.Tests");
        Environment.SetEnvironmentVariable("AdminUser__Password", "Admin-Test-1!");
        Environment.SetEnvironmentVariable("SeedData__StudentPassword", "Seed-Student-Test-1!");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "Server=(localdb)\\dummy;Database=dummy;Trusted_Connection=True;");
        Environment.SetEnvironmentVariable("Payment__MockEnabled", "true");
        Environment.SetEnvironmentVariable("Sitemap__BaseUrl", "https://tests.local");
        // The assistant defaults to enabled; test hosts must stay Ollama-free.
        Environment.SetEnvironmentVariable("Assistant__Enabled", "false");
    }

    /// <summary>The host environment; the Production subclass exercises the Release-only paths (static asset manifest).</summary>
    protected virtual string EnvironmentName => "Development";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("Storage:UploadsPath", UploadsPath);

        builder.ConfigureTestServices(services =>
        {
            // Swap the production SQL Server provider for a test provider. The options-configuration
            // delegate (which calls UseSqlServer) must also be removed, otherwise EF Core applies
            // BOTH providers and throws "Only a single database provider can be registered". That
            // type is internal, so it is matched by name.
            var efDescriptors = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                d.ServiceType == typeof(ApplicationDbContext) ||
                (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") ?? false)).ToList();
            foreach (var d in efDescriptors)
                services.Remove(d);

            ConfigureDatabase(services);

            // The bulk student seeder hosted service is irrelevant to tests.
            var hosted = services.Where(d => d.ImplementationType == typeof(BulkStudentSeedingService)).ToList();
            foreach (var d in hosted)
                services.Remove(d);
        });
    }

    /// <summary>
    /// Registers the <see cref="ApplicationDbContext"/> test provider. The default is the EF Core
    /// InMemory provider (fast, no schema); <see cref="SqliteWebAppFactory"/> overrides this with a
    /// real relational SQLite database so constraint-sensitive suites exercise unique indexes,
    /// <c>EF.Functions.Like</c> translation, and the soft-delete query filters that InMemory can't (TEST-1).
    /// </summary>
    protected virtual void ConfigureDatabase(IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(_dbName));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            DeleteUploads();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteUploads();
        GC.SuppressFinalize(this);
    }

    private void DeleteUploads()
    {
        try
        {
            if (Directory.Exists(UploadsPath))
                Directory.Delete(UploadsPath, recursive: true);
        }
        catch (IOException)
        {
            // A scanner can hold a file for a moment; a leftover folder in the temp directory is harmless.
        }
    }

    /// <summary>Creates an HttpClient carrying a valid Bearer token for a freshly-seeded user in the given role.</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(string role)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@test.com";
        using var scope = Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "User",
            EmailConfirmed = true,
            IsEnabled = true
        };
        await um.CreateAsync(user, TestPassword);
        await um.AddToRoleAsync(user, role);

        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var (token, _) = await tokenService.GenerateAccessTokenAsync(user);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Like <see cref="CreateAuthenticatedClientAsync"/> but also returns the seeded user's id (for seeding owned data).</summary>
    public async Task<(HttpClient Client, string UserId)> CreateAuthenticatedClientWithIdAsync(string role)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@test.com";
        using var scope = Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "User",
            EmailConfirmed = true,
            IsEnabled = true
        };
        await um.CreateAsync(user, TestPassword);
        await um.AddToRoleAsync(user, role);

        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var (token, _) = await tokenService.GenerateAccessTokenAsync(user);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, user.Id);
    }

    /// <summary>
    /// Like <see cref="CreateAuthenticatedClientAsync"/> but assigns the given subscription tier
    /// so plan-gated endpoints (e.g. certificate issuance) can be reached.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientWithPlanAsync(string role, SubscriptionTier tier)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@test.com";
        using var scope = Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "User",
            EmailConfirmed = true,
            IsEnabled = true
        };
        await um.CreateAsync(user, TestPassword);
        await um.AddToRoleAsync(user, role);

        var subService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();
        var plans = await subService.GetPlansAsync();
        var plan = plans.First(p => p.Tier == tier);
        await ((SubscriptionService)subService).AssignPlanAsync(user.Id, plan.Id);
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.SaveChangesAsync();

        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var (token, _) = await tokenService.GenerateAccessTokenAsync(user);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>A client whose session is an admin logged in as a new member.</summary>
    public async Task<(HttpClient Client, string UserId)> CreateImpersonatingClientAsync()
    {
        var (_, userId) = await CreateAuthenticatedClientWithIdAsync("Student");
        using var scope = Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(userId);
        var (token, _) = await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateImpersonationTokenAsync(user!, "admin-1");
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    /// <summary>Runs an arbitrary seeding action against the shared InMemory database.</summary>
    public async Task SeedAsync(Func<ApplicationDbContext, Task> seed)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await seed(db);
    }

    /// <summary>Seeds an email-confirmed, enabled user (for endpoints like /login that require confirmation).</summary>
    public async Task CreateConfirmedUserAsync(string email, string password, string role = "Student")
    {
        using var scope = Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "User",
            EmailConfirmed = true,
            IsEnabled = true
        };
        await um.CreateAsync(user, password);
        await um.AddToRoleAsync(user, role);
    }
}

[CollectionDefinition("web")]
public sealed class WebCollectionDefinition : ICollectionFixture<CustomWebAppFactory>;
