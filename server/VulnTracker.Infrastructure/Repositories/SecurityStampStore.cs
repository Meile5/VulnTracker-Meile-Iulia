using Microsoft.EntityFrameworkCore;
using VulnTracker.Application.Interfaces;
using VulnTracker.Domain.Entities;
using VulnTracker.Infrastructure.Database;

namespace VulnTracker.Infrastructure.Repositories;

public sealed class SecurityStampStore(AppDbContext db) : ISecurityStampStore
{
    public async Task<int> GetVersionAsync(string subject, CancellationToken ct)
    {
        var row = await db.UserSecurityStamps.FindAsync([subject], ct);
        if (row is not null) return row.RoleVersion;

        db.UserSecurityStamps.Add(new UserSecurityStamp { KeycloakSubject = subject, RoleVersion = 1 });
        await db.SaveChangesAsync(ct);
        return 1;
    }

    public async Task IncrementAsync(string subject, CancellationToken ct)
    {
        var row = await db.UserSecurityStamps.FindAsync([subject], ct);
        if (row is null)
            db.UserSecurityStamps.Add(new UserSecurityStamp { KeycloakSubject = subject, RoleVersion = 2 });
        else
            row.RoleVersion++;

        await db.SaveChangesAsync(ct);
    }
}
