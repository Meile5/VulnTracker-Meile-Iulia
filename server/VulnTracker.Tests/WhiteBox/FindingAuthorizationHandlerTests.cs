using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using VulnTracker.Api.Authorization;
using VulnTracker.Domain.Entities;
using Xunit;

namespace VulnTracker.Tests.WhiteBox;

[Trait("Technique", "WhiteBox")]
public class FindingAuthorizationHandlerTests
{
    private readonly FindingAuthorizationHandler _handler = new();

    private static ClaimsPrincipal User(string role, string? sub = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (sub is not null) claims.Add(new Claim("sub", sub));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private async Task<bool> CanUpdate(ClaimsPrincipal user, Finding finding)
    {
        var context = new AuthorizationHandlerContext(new[] { FindingOperations.Update }, user, finding);
        await _handler.HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task P1_OtherOperation_IsIgnored()
    {
        var context = new AuthorizationHandlerContext(
            new[] { new OperationAuthorizationRequirement { Name = "Delete" } },
            User(Roles.PM),
            new Finding());

        await _handler.HandleAsync(context);

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public async Task P2_Analyst_CanUpdate()
    {
        Assert.True(await CanUpdate(User(Roles.Analyst), new Finding { AssigneeId = "other" }));
    }

    [Fact]
    public async Task P3_PM_CanUpdate()
    {
        Assert.True(await CanUpdate(User(Roles.PM), new Finding { AssigneeId = "other" }));
    }

    [Fact]
    public async Task P4_Auditor_CannotUpdate()
    {
        Assert.False(await CanUpdate(User(Roles.Auditor, sub: "dev-123"), new Finding { AssigneeId = "dev-123" }));
    }

    [Fact]
    public async Task P5_DeveloperWithoutId_CannotUpdate_UnassignedFinding()
    {
        Assert.False(await CanUpdate(User(Roles.Developer), new Finding { AssigneeId = null }));
    }

    [Fact]
    public async Task P6_Developer_CannotUpdate_SomeoneElsesFinding()
    {
        Assert.False(await CanUpdate(User(Roles.Developer, sub: "dev-123"), new Finding { AssigneeId = "other" }));
    }

    [Fact]
    public async Task P7_Developer_CanUpdate_OwnFinding()
    {
        Assert.True(await CanUpdate(User(Roles.Developer, sub: "dev-123"), new Finding { AssigneeId = "dev-123" }));
    }
}
