using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using VulnTracker.Api.Authorization;
using VulnTracker.Domain.Entities;
using Xunit;

namespace VulnTracker.Tests;

public class FindingAuthorizationHandlerTests
{
    private readonly FindingAuthorizationHandler _handler = new();

    private static ClaimsPrincipal UserWithRole(string role, string? sub = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (sub is not null) claims.Add(new Claim("sub", sub));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private async Task<bool> Authorize(ClaimsPrincipal user, Finding finding)
    {
        var context = new AuthorizationHandlerContext(
            new[] { FindingOperations.Update }, user, finding);

        await _handler.HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task Analyst_CanUpdateAnyFinding()
    {
        var user = UserWithRole(Roles.Analyst);
        var finding = new Finding { AssigneeId = "someone-else" };

        Assert.True(await Authorize(user, finding));
    }

    [Fact]
    public async Task PM_CanUpdateAnyFinding()
    {
        var user = UserWithRole(Roles.PM);
        var finding = new Finding { AssigneeId = "someone-else" };

        Assert.True(await Authorize(user, finding));
    }

    [Fact]
    public async Task Developer_CanUpdate_WhenAssignedToThem()
    {
        var user = UserWithRole(Roles.Developer, sub: "dev-123");
        var finding = new Finding { AssigneeId = "dev-123" };

        Assert.True(await Authorize(user, finding));
    }

    [Fact]
    public async Task Developer_CannotUpdate_WhenNotAssignedToThem()
    {
        var user = UserWithRole(Roles.Developer, sub: "dev-123");
        var finding = new Finding { AssigneeId = "someone-else" };

        Assert.False(await Authorize(user, finding));
    }

    [Fact]
    public async Task Auditor_CanNeverUpdate()
    {
        var user = UserWithRole(Roles.Auditor);
        var finding = new Finding { AssigneeId = "doesnt-matter" };

        Assert.False(await Authorize(user, finding));
    }
}