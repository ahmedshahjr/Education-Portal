namespace EducationPortal.Domain.Enums;

/// <summary>
/// How a bulk student import (EDP-32) ended. <see cref="Imported"/> means every student of the file was created;
/// <see cref="Refused"/> means the file had errors and nothing was saved, so the batch keeps its error report. Stored as its
/// number and sent over the API by name (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum StudentImportOutcome
{
    Imported = 1,
    Refused = 2,
}
