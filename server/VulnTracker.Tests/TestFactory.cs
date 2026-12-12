using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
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
        var dbName = Guid.NewGuid().ToString();

        return factory.WithWebHostBuilder(builder =>
        {
            // FieldEncryptor fails closed when no key is configured, Throwaway test key:
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Crypto:CurrentKeyId"] = "test",
                    ["Crypto:Keys:test"] = Convert.ToBase64String(new byte[32])
                }));

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(dbName));
                
                services.AddAuthentication(options =>
                    {
                        options.DefaultScheme = TestAuthHandler.SchemeName;
                        options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                        options.DefaultForbidScheme = TestAuthHandler.SchemeName;
                    })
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
//aaaaaaa