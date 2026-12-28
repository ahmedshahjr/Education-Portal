namespace EducationPortal.Application.Transport.Common;

/// <summary>Which seats the allocation list shows: all, the open ones, or the ended ones (EDP-71).</summary>
public enum AllocationState
{
    All = 0,
    Active = 1,
    Ended = 2,
}
