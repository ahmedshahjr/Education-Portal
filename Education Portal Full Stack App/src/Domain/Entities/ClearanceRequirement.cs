using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One clearance a country pack requires (EDP-53), for every staff member or only for a track or a non-teaching department.
/// </summary>
public sealed record ClearanceRequirement(ClearanceType Type, StaffTrack? Track = null, NonTeachingDepartment? Department = null)
{
    /// <summary>
    /// Whether the requirement binds a person with this track and department. A person without a staff profile has no track,
    /// and every requirement binds them, so an unknown role never passes a gate it might have to fail.
    /// </summary>
    public bool AppliesTo(StaffTrack? track, NonTeachingDepartment? department) =>
        track is null || ((Track is null || Track == track) && (Department is null || Department == department));
}
