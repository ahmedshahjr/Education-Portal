namespace EducationPortal.Domain.Enums;

/// <summary>
/// The teacher's verdict on a student's homework (EDP-61): done, partly done or not handed in. Stored as its number and sent over
/// the API by name (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum HomeworkCompletion
{
    Completed = 1,
    Incomplete = 2,
    Missing = 3,
}
