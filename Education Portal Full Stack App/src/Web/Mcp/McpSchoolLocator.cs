using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Web.Mcp;

/// <summary>
/// Puts the request in the school the token is for, when the host allows it (ADR-029 section 4): the host's own school, or
/// on the master domain a school that has no domain. The master tenant has no tokens.
/// </summary>
public sealed class McpSchoolLocator(ICurrentTenant tenant, CurrentTenant currentTenant, ITenantResolver resolver, IApplicationDbContext database)
{
    public async Task<bool> EnterAsync(Guid schoolPublicId, CancellationToken cancellationToken)
    {
        var school = await database.Schools.AsNoTracking()
            .Where(s => s.PublicId == schoolPublicId && !s.IsMaster)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (school is not { } schoolId || !tenant.IsResolved)
        {
            return false;
        }

        if (!tenant.IsMaster)
        {
            return tenant.SchoolId == schoolId;
        }

        if (await resolver.ResolveSchoolWithoutDomainAsync(schoolId, cancellationToken) is not { } hosted)
        {
            return false;
        }

        currentTenant.ActAsSchoolWithoutDomain(hosted);
        return true;
    }
}
