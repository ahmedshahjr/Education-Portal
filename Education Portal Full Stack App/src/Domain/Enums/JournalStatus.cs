namespace EducationPortal.Domain.Enums;

/// <summary>A posted entry is immutable; it becomes <see cref="Reversed"/> once a reversing entry is posted (EDP-45).</summary>
public enum JournalStatus
{
    Posted = 1,
    Reversed = 2,
}
