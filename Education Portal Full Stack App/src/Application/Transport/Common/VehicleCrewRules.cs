using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Common;

/// <summary>
/// Who may ride with the children as a vehicle's driver or conductor (EDP-71): a person of the school with a verified, unexpired driving
/// licence and police clearance from HR, and every clearance the school's country pack asks for.
/// </summary>
public static class VehicleCrewRules
{
    /// <summary>Returns the person's internal id, or refuses with <c>CLEARANCE_REQUIRED</c> naming <paramref name="field"/>.</summary>
    public static async Task<int> ResolveClearedAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int schoolId,
        Guid personId,
        string field,
        CancellationToken cancellationToken)
    {
        var staffId = await context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(personId, cancellationToken);

        try
        {
            await StaffClearanceRules.EnsureClearedAsync(context, clock, staffId, ClearanceType.DrivingLicence, cancellationToken);
            await StaffClearanceRules.EnsureClearedAsync(context, clock, staffId, ClearanceType.PoliceClearance, cancellationToken);
            await StaffClearanceRules.EnsureRequiredForSchoolAsync(context, clock, schoolId, staffId, cancellationToken);
        }
        catch (ClearanceRequiredException refused)
        {
            throw new ClearanceRequiredException(refused.Type, field);
        }

        return staffId;
    }
}
