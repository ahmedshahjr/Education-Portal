namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where an exit stands (EDP-54): in progress while a department has not cleared, cleared when all three have, and completed
/// once the principal signs it off. Derived from the exit record, never stored.
/// </summary>
public enum ExitClearanceStatus
{
    InProgress = 1,

    Cleared = 2,

    Completed = 3,
}
