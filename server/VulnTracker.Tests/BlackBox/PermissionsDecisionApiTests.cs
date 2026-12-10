using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using VulnTracker.Api.Authorization;
using VulnTracker.Api.Contracts;
using VulnTracker.Application.DTOs;
using VulnTracker.Domain.Enums;
using Xunit;

namespace VulnTracker.Tests.BlackBox;

[Trait("Technique", "BlackBox")]
public class PermissionsDecisionApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string DevSub = "dev-123";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public PermissionsDecisionApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithTestServices();
    }

    private static CreateFindingRequest NewFinding() => new()
    {
        Title = "Test finding",
        Description = "desc",
        AffectedAsset = "asset",
        Severity = Severity.High
    };

    private async Task<Guid> CreateFindingAsync(string? assignedTo = null)
    {
        var pm = _factory.CreateAuthenticatedClient(Roles.PM);
        var created = await pm.PostAsJsonAsync("/api/findings", NewFinding(), _json);
        var finding = await created.Content.ReadFromJsonAsync<FindingResponse>(_json);

        if (assignedTo is not null)
            await pm.PostAsJsonAsync($"/api/findings/{finding!.Id}/assign", new AssignFindingRequest(assignedTo, null));

        return finding!.Id;
    }

    // Rules R1-R6 of the update decision table in BLACKBOX.md
    [Theory]
    [InlineData(Roles.Analyst, false, HttpStatusCode.OK)]
    [InlineData(Roles.PM, false, HttpStatusCode.OK)]
    [InlineData(Roles.Developer, true, HttpStatusCode.OK)]
    [InlineData(Roles.Developer, false, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Auditor, false, HttpStatusCode.Forbidden)]
    [InlineData(null, false, HttpStatusCode.Unauthorized)]
    public async Task UpdateFinding(string? role, bool assignedToCaller, HttpStatusCode expected)
    {
        var id = await CreateFindingAsync(assignedToCaller ? DevSub : null);
        var client = role is null
            ? _factory.CreateClient()
            : _factory.CreateAuthenticatedClient(role, DevSub);

        var response = await client.PutAsJsonAsync(
            $"/api/findings/{id}", new UpdateFindingRequest("Updated title", null, null, null));

        Assert.Equal(expected, response.StatusCode);
    }

    // One allowed and one denied role per action (roles with the same rights are one class)
    [Theory]
    [InlineData("create", Roles.Analyst, HttpStatusCode.Created)]
    [InlineData("create", Roles.Developer, HttpStatusCode.Forbidden)]
    [InlineData("assign", Roles.PM, HttpStatusCode.OK)]
    [InlineData("assign", Roles.Auditor, HttpStatusCode.Forbidden)]
    [InlineData("setSla", Roles.PM, HttpStatusCode.OK)]
    [InlineData("setSla", Roles.Analyst, HttpStatusCode.Forbidden)]
    [InlineData("auditLog", Roles.Auditor, HttpStatusCode.OK)]
    [InlineData("auditLog", Roles.Developer, HttpStatusCode.Forbidden)]
    public async Task OtherActions(string action, string role, HttpStatusCode expected)
    {
        var client = _factory.CreateAuthenticatedClient(role, DevSub);

        var response = action switch
        {
            "create" => await client.PostAsJsonAsync("/api/findings", NewFinding(), _json),
            "assign" => await client.PostAsJsonAsync(
                $"/api/findings/{await CreateFindingAsync()}/assign", new AssignFindingRequest(DevSub, null)),
            "setSla" => await client.PutAsJsonAsync("/api/sla", new SetSlaRequest("High", 30)),
            "auditLog" => await client.GetAsync("/api/audit-logs"),
            _ => throw new ArgumentException(action)
        };

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_IsRejected()
    {
        var response = await _factory.CreateClient().GetAsync("/api/findings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
