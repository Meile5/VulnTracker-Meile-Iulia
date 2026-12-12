namespace VulnTracker.Application.Interfaces;

// no email on purpose, nothing uses it
public record KeycloakUser(Guid Id, string Username,
    string? FirstName, string? LastName, IReadOnlyList<string> Roles);

public interface IKeycloakAdminClient
{
    Task<IReadOnlyList<KeycloakUser>> ListUsersAsync(CancellationToken ct);
    Task<bool> UserExistsAsync(Guid id, CancellationToken ct);
    Task SetRolesAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct);
    Task LogoutUserAsync(Guid userId, CancellationToken ct);
}

