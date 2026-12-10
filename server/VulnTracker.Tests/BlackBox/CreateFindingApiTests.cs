using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using VulnTracker.Api.Authorization;
using VulnTracker.Application.DTOs;
using VulnTracker.Domain.Enums;
using Xunit;

namespace VulnTracker.Tests.BlackBox;

[Trait("Technique", "BlackBox")]
public class CreateFindingApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _pm;
    private readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public CreateFindingApiTests(WebApplicationFactory<Program> factory)
    {
        _pm = factory.WithTestServices().CreateAuthenticatedClient(Roles.PM);
    }

    private static CreateFindingRequest Request(
        string title = "SQL injection in login form",
        string description = "Unsanitised username parameter",
        string asset = "customer-portal",
        decimal? cvss = 8.1m) => new()
    {
        Title = title,
        Description = description,
        AffectedAsset = asset,
        Severity = Severity.High,
        CvssScore = cvss
    };

    [Fact]
    public async Task ValidFinding_CanBeCreatedAndFetched()
    {
        var create = await _pm.PostAsJsonAsync("/api/findings", Request(), _json);
        var created = await create.Content.ReadFromJsonAsync<FindingResponse>(_json);
        var get = await _pm.GetAsync($"/api/findings/{created!.Id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var response = await _pm.GetAsync($"/api/findings/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(1, HttpStatusCode.Created)]
    [InlineData(200, HttpStatusCode.Created)]
    [InlineData(201, HttpStatusCode.BadRequest)]
    public async Task Title_LengthBoundaries(int length, HttpStatusCode expected)
    {
        var response = await _pm.PostAsJsonAsync(
            "/api/findings", Request(title: new string('a', length)), _json);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(-0.1, HttpStatusCode.BadRequest)]
    [InlineData(0.0, HttpStatusCode.Created)]
    [InlineData(10.0, HttpStatusCode.Created)]
    [InlineData(10.1, HttpStatusCode.BadRequest)]
    [InlineData(null, HttpStatusCode.Created)]
    public async Task CvssScore_Boundaries(double? cvss, HttpStatusCode expected)
    {
        decimal? score = cvss is null ? null : (decimal)cvss.Value;

        var response = await _pm.PostAsJsonAsync("/api/findings", Request(cvss: score), _json);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task MissingDescription_ReturnsBadRequest()
    {
        var response = await _pm.PostAsJsonAsync("/api/findings", Request(description: ""), _json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
