namespace VulnTracker.Application.Interfaces;

public interface ISecurityStampStore
{
    Task<int> GetVersionAsync(string subject, CancellationToken ct);
    Task IncrementAsync(string subject, CancellationToken ct);
}
