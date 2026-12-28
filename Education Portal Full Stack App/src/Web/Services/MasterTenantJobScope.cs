using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Web.Services;

/// <summary>
/// Makes a background job's scope act as the master tenant (SEC-AUTHZ-13). Every scheduled job that works across schools
/// calls this first, in its own scope, so the tenant filters are bypassed only for the master.
/// </summary>
public static class MasterTenantJobScope
{
    /// <returns>False, with nothing changed, when there is no master tenant yet (an empty database).</returns>
    public static async Task<bool> EnterAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var context = services.GetRequiredService<IApplicationDbContext>();
        var master = await context.Schools
            .Where(s => s.IsMaster)
            .Select(s => new { s.Id, s.TenantId })
            .SingleOrDefaultAsync(cancellationToken);
        if (master is null)
        {
            return false;
        }

        var currentTenant = services.GetRequiredService<CurrentTenant>();
        currentTenant.Set(new ResolvedTenant(master.Id, master.TenantId, IsMaster: true));
        currentTenant.GrantMasterBypass();
        return true;
    }
}
