using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VulnTracker.Tests;

// Fake login for tests. A test sends an "X-Test-Role" header (and optionally
// "X-Test-Sub" for the user id) instead of actually logging in through Keycloak.
// With no header, it behaves like an anonymous request and returns a plain 401
// on challenge, instead of the real app trying to reach Keycloak and crashing.
public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Role", out var role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new("role", role.ToString()) };
        if (Request.Headers.TryGetValue("X-Test-Sub", out var sub))
            claims.Add(new Claim("sub", sub.ToString()));

        // roleType "role" matches Program.cs's TokenValidationParameters.RoleClaimType,
        // so User.IsInRole(...) behaves the same as it does against a real login.
        var identity = new ClaimsIdentity(claims, SchemeName, ClaimTypes.Name, "role");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}