using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VulnTracker.Api.Authorization;
using VulnTracker.Api.Contracts;
using VulnTracker.Application.Interfaces;

namespace VulnTracker.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(IKeycloakAdminClient kc, ISecurityStampStore stamps) : ControllerBase
{
    public record SetRolesRequest(string[] Roles);

    private static string DisplayNameOf(KeycloakUser u) =>
        string.Join(' ', new[] { u.FirstName, u.LastName }.Where(s => !string.IsNullOrWhiteSpace(s))) is { Length: > 0 } n
            ? n
            : u.Username;

    // assignee picker (analyst + pm)
    [HttpGet]
    [Authorize(Policy = Policies.CanAssignFinding)]
    public async Task<ActionResult<IReadOnlyList<AssigneeResponse>>> List(CancellationToken ct) =>
        Ok((await kc.ListUsersAsync(ct)).Select(u => new AssigneeResponse(u.Id, DisplayNameOf(u), u.Roles)));

    // roles panel (pm)
    [HttpGet("roles")]
    [Authorize(Policy = Policies.CanManageUsers)]
    public async Task<ActionResult<IReadOnlyList<UserRolesResponse>>> ListWithRoles(CancellationToken ct) =>
        Ok((await kc.ListUsersAsync(ct)).Select(u => new UserRolesResponse(u.Id, u.Username, DisplayNameOf(u), u.Roles)));

    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = Policies.CanManageUsers)]
    public async Task<IActionResult> SetRoles(Guid id, SetRolesRequest req, CancellationToken ct)
    {
        // don't let a PM remove their own PM role and lock themselves out
        if (User.FindFirst("sub")?.Value == id.ToString() && !req.Roles.Contains(Roles.PM))
            return BadRequest(new { error = "You cannot remove your own PM role." });

        if (!await kc.UserExistsAsync(id, ct)) return NotFound();

        await kc.SetRolesAsync(id, req.Roles, ct);
        await stamps.IncrementAsync(id.ToString(), ct);  
        await kc.LogoutUserAsync(id, ct);  
        return NoContent();
    }
}

