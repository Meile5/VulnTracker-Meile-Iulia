using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using VulnTracker.Api.Authorization;
using VulnTracker.Api.Contracts;
using VulnTracker.Application.DTOs;
using Xunit;

namespace VulnTracker.Tests.BlackBox;

[Trait("Technique", "BlackBox")]
public class SlaApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _pm;

    public SlaApiTests(WebApplicationFactory<Program> factory)
    {
        _pm = factory.WithTestServices().CreateAuthenticatedClient(Roles.PM);
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(1, HttpStatusCode.OK)]
    [InlineData(365, HttpStatusCode.OK)]
    [InlineData(366, HttpStatusCode.BadRequest)]
    public async Task Days_BoundaryValues(int days, HttpStatusCode expected)
    {
        var response = await _pm.PutAsJsonAsync("/api/sla", new SetSlaRequest("High", days));

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("High", HttpStatusCode.OK)]
    [InlineData("urgent", HttpStatusCode.BadRequest)]
    [InlineData("99", HttpStatusCode.BadRequest)]
    public async Task Severity_EquivalenceClasses(string severity, HttpStatusCode expected)
    {
        var response = await _pm.PutAsJsonAsync("/api/sla", new SetSlaRequest(severity, 30));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task NewTarget_IsReturnedByList_AndOtherSeveritiesKeepTheirDefaults()
    {
        await _pm.PutAsJsonAsync("/api/sla", new SetSlaRequest("High", 14));

        var slas = (await _pm.GetFromJsonAsync<List<SlaResponse>>("/api/sla"))!;

        Assert.Equal(14, slas.Single(s => s.Severity == "High").Days);
        Assert.Equal(7, slas.Single(s => s.Severity == "Critical").Days);
    }
}
