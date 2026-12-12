using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VulnTracker.Api.Authorization;
using VulnTracker.Application.Interfaces;
using Xunit;

namespace VulnTracker.Tests.BlackBox;

// excessive data exposure: no email in the user responses
[Trait("Technique", "BlackBox")]
public class UsersApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public UsersApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithTestServices().WithWebHostBuilder(b =>
            b.ConfigureServices(s =>
            {
                s.RemoveAll<IKeycloakAdminClient>();
                s.AddSingleton<IKeycloakAdminClient, FakeKeycloak>();
            }));
    }

    private static async Task<JsonElement[]> ReadArrayAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.EnumerateArray().Select(e => e.Clone()).ToArray();
    }

    private static string[] PropertyNames(JsonElement e) =>
        e.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).ToArray();

    [Theory]
    [InlineData(Roles.Analyst)]
    [InlineData(Roles.PM)]
    public async Task Assignees_HaveOnlyMinimalFields(string role)
    {
        var users = await ReadArrayAsync(await _factory.CreateAuthenticatedClient(role).GetAsync("/api/users"));

        Assert.NotEmpty(users);
        foreach (var u in users)
            Assert.Equal(new[] { "displayname", "id", "roles" }, PropertyNames(u).Order().ToArray());
    }

    [Fact]
    public async Task UsersWithRoles_ForPm_HasNoEmail()
    {
        var users = await ReadArrayAsync(await _factory.CreateAuthenticatedClient(Roles.PM).GetAsync("/api/users/roles"));

        Assert.NotEmpty(users);
        foreach (var u in users)
        {
            Assert.DoesNotContain("email", PropertyNames(u));
            Assert.Contains("username", PropertyNames(u));
        }
    }

    [Theory]
    [InlineData("/api/users", Roles.Developer, HttpStatusCode.Forbidden)]
    [InlineData("/api/users", Roles.Auditor, HttpStatusCode.Forbidden)]
    [InlineData("/api/users/roles", Roles.Analyst, HttpStatusCode.Forbidden)]
    [InlineData("/api/users/roles", Roles.Developer, HttpStatusCode.Forbidden)]
    [InlineData("/api/users/roles", Roles.Auditor, HttpStatusCode.Forbidden)]
    public async Task Endpoints_AreRestrictedByRole(string url, string role, HttpStatusCode expected)
    {
        var response = await _factory.CreateAuthenticatedClient(role).GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/users")]
    [InlineData("/api/users/roles")]
    public async Task Anonymous_IsRejected(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class FakeKeycloak : IKeycloakAdminClient
    {
        public Task<IReadOnlyList<KeycloakUser>> ListUsersAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<KeycloakUser>>(new[]
            {
                new KeycloakUser(Guid.NewGuid(), "test-dev", "Dana", "Dev", new[] { Roles.Developer }),
                new KeycloakUser(Guid.NewGuid(), "test-analyst", null, null, new[] { Roles.Analyst }),
            });

        public Task<bool> UserExistsAsync(Guid id, CancellationToken ct) => Task.FromResult(true);
        public Task SetRolesAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct) => Task.CompletedTask;
        public Task LogoutUserAsync(Guid userId, CancellationToken ct) => Task.CompletedTask;
    }
}
