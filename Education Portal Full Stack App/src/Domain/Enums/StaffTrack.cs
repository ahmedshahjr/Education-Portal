namespace EducationPortal.Domain.Enums;

/// <summary>
/// The track of a staff member (EDP-52): a teaching profile (qualifications, subjects, periods) or a non-teaching profile
/// (department, designation, shift). Exactly one per employee. Stored as its number and sent over the API by name
/// (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum StaffTrack
{
    Teaching = 1,
    NonTeaching = 2,
}
