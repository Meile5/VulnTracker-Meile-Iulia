using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VulnTracker.Infrastructure.Database;

namespace VulnTracker.Tests;

public static class TestFactory
{
    // Swaps the real Postgres + Keycloak login for an in-memory database and the
    // fake "Test" auth scheme, so every test class can build on the same setup.
    public static WebApplicationFactory<Program> WithTestServices(this WebApplicationFactory<Program> factory)
    {
        // Generated once per factory, not inside the lambda below: DbContextOptions
        // is resolved per request scope, so a Guid.NewGuid() inside the lambda would
        // hand every single request a brand new, empty database.
        var dbName = Guid.NewGuid().ToString();

        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(dbName));

                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            });
        });
    }

    // A client "logged in" as the given role. Pass sub for tests that need a
    // specific user id (e.g. a developer who must match a finding's AssigneeId).
    public static HttpClient CreateAuthenticatedClient(this WebApplicationFactory<Program> factory, string role, string? sub = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        if (sub is not null)
            client.DefaultRequestHeaders.Add("X-Test-Sub", sub);
        return client;
    }
}