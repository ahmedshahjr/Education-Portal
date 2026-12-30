using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A clearance that the master tenant has entered as required by a country pack (EDP-53). Platform reference data, so it has
/// no <c>SchoolId</c>. It binds every school bound to the pack.
/// </summary>
public class CountryClearanceRequirement : BaseAuditableEntity
{
    private CountryClearanceRequirement()
    {
        // For EF Core.
        PackCode = string.Empty;
    }

    private CountryClearanceRequirement(string packCode, ClearanceType type, StaffTrack? track, NonTeachingDepartment? department)
    {
        PackCode = packCode;
        Type = type;
        Track = track;
        Department = department;
    }

    /// <summary>The code of the pack that requires the clearance, for every version of the pack.</summary>
    public string PackCode { get; private set; }

    public ClearanceType Type { get; private set; }

    /// <summary>The track the requirement binds, or <c>null</c> for both tracks.</summary>
    public StaffTrack? Track { get; private set; }

    /// <summary>The non-teaching department the requirement binds, or <c>null</c> for every department.</summary>
    public NonTeachingDepartment? Department { get; private set; }

    public static CountryClearanceRequirement Create(string packCode, ClearanceType type, StaffTrack? track, NonTeachingDepartment? department)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(packCode.Length, CountryPack.CodeMaxLength, nameof(packCode));
        if (department is not null && track != StaffTrack.NonTeaching)
        {
            throw new ArgumentException("A department applies to the non-teaching track only.", nameof(department));
        }

        return new CountryClearanceRequirement(packCode.Trim().ToUpperInvariant(), type, track, department);
    }

    public ClearanceRequirement ToRequirement() => new(Type, Track, Department);
}
