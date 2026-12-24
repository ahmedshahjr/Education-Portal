namespace EducationPortal.Domain.Enums;

/// <summary>
/// How students hand in an assignment (EDP-61). Stored as its number and sent over the API by name (ENG-ENUM-01..03):
/// never change or reuse a number, and never rename a member.
/// </summary>
public enum AssignmentSubmissionMode
{
    PhysicalNotebook = 1,
    DigitalUpload = 2,
}
