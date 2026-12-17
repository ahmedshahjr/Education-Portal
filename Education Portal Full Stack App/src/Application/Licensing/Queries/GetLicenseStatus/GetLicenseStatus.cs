using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Licensing.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Licensing.Queries.GetLicenseStatus;

/// <summary>
/// The licence state of the school: its status, whether it is restricted, and the lease in force (EDP-21). Any signed-in
/// user may read it, so the restricted-mode banner shows on every page. Reading it records the time observed, which is
/// what detects a clock moved back.
/// </summary>
[Authorize(Module = ModuleCode.School)]
public record GetLicenseStatusQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }
}

public class GetLicenseStatusQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetLicenseStatusQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, TimeProvider clock)
    {
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<LicenseStatusDto> Handle(GetLicenseStatusQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var now = _clock.GetUtcNow();

        var state = await _context.LicenseStates.SingleOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken);
        var current = await LicenseReader.CurrentLeaseAsync(_context, schoolId, cancellationToken);
        var offline = state?.OfflineDeployment ?? false;

        // A rolled-back clock never lowers the mark, and an offline school keeps it current (Observe only moves it forward).
        if (state is not null && offline && !LicenseRules.IsClockRolledBack(now, state.LastObservedUtc))
        {
            state.Observe(now);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var status = LicenseRules.Evaluate(offline, current, state?.LastObservedUtc, now);

        return new LicenseStatusDto(
            offline,
            status,
            LicenseRules.IsRestricted(status),
            current is null ? null : new LicenseLeaseDto(
                current.SequenceNumber,
                current.KeyId,
                current.CountryPackCode,
                current.Modules,
                current.IssuedUtc,
                current.ExpiresUtc),
            state?.LastObservedUtc);
    }
}
