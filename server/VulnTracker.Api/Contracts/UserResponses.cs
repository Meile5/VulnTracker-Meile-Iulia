namespace VulnTracker.Api.Contracts;

// assignee picker (analyst + pm), only what the dropdown shows
public record AssigneeResponse(Guid Id, string DisplayName, IReadOnlyList<string> Roles);

public record UserRolesResponse(Guid Id, string Username, string DisplayName, IReadOnlyList<string> Roles);
