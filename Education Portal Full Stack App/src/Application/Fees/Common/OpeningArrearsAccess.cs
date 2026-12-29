using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Whether the caller may bring opening arrears onto a campus (EDP-42): the Fees module is on there and the caller may create
/// fees on it. Importing students alone does not give the right to put money on their accounts.
/// </summary>
public class OpeningArrearsAccess
{
    private readonly IModuleAccess _modules;
    private readonly ICampusAccess _campusAccess;

    public OpeningArrearsAccess(IModuleAccess modules, ICampusAccess campusAccess)
    {
        _modules = modules;
        _campusAccess = campusAccess;
    }

    public async Task<bool> IsAllowedAsync(int schoolId, int campusId, CancellationToken cancellationToken)
    {
        if (!await _modules.HasModuleAsync(schoolId, ModuleCode.Fees, campusId, cancellationToken))
        {
            return false;
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.Create, cancellationToken);
        return allowed is null || allowed.Contains(campusId);
    }
}
