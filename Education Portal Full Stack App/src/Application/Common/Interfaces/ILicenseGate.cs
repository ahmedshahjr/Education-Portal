namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Refuses an operational write when the school is in Read-Only Restricted Mode (EDP-21). The request rules call it for
/// every command of a school that is not the master tenant, unless the command is marked <c>AllowWhileRestricted</c>.
/// </summary>
public interface ILicenseGate
{
    /// <summary>Throws <c>LicenseRestrictedException</c> when the school's lease does not allow writes. Does nothing for cloud schools.</summary>
    Task EnsureWritableAsync(int schoolId, CancellationToken cancellationToken);
}
