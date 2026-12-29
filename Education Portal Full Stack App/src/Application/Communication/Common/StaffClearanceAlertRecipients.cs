using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The accounts that hear about an expiring clearance (EDP-53): the school's administrators, and the people of the clearance's
/// campus whose role lets them record (HR, the Edit right) or verify (the principal, the Approve right) clearances there.
/// </summary>
public sealed class StaffClearanceAlertRecipients
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IRoleRights _roleRights;

    public StaffClearanceAlertRecipients(IApplicationDbContext context, IIdentityService identityService, IRoleRights roleRights)
    {
        _context = context;
        _identityService = identityService;
        _roleRights = roleRights;
    }

    public async Task<IReadOnlyList<string>> AccountIdsAsync(int schoolId, int campusId, CancellationToken cancellationToken)
    {
        var recipients = new HashSet<string>(await SchoolAdministrators.AccountIdsAsync(_identityService, schoolId));

        var personIds = await _context.UserCampuses
            .AsNoTracking()
            .Where(u => u.SchoolId == schoolId && u.CampusId == campusId)
            .Select(u => u.UserDetailsId)
            .ToListAsync(cancellationToken);
        foreach (var account in await _identityService.FindAccountIdsAsync(schoolId, personIds))
        {
            if (await HoldsAsync(account, schoolId, campusId, AccessRight.Edit, cancellationToken)
                || await HoldsAsync(account, schoolId, campusId, AccessRight.Approve, cancellationToken))
            {
                recipients.Add(account);
            }
        }

        return [.. recipients];
    }

    private async Task<bool> HoldsAsync(string account, int schoolId, int campusId, AccessRight right, CancellationToken cancellationToken)
    {
        var campuses = await _roleRights.GetRightCampusIdsAsync(account, schoolId, ModuleCode.HrPayroll, right, cancellationToken);
        return campuses is null || campuses.Contains(campusId);
    }
}
