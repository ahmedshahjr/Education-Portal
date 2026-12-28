namespace EducationPortal.Domain.Attendance;

/// <summary>
/// The attendance percentage of a register or a summary (EDP-33). Present and Late count as a full day, HalfDay as half a day,
/// Absent as none. An Excused day is left out of the count, so a leave approved by the school does not lower the percentage.
/// There are no marked days to count, so there is no percentage.
/// </summary>
public static class AttendancePercentage
{
    public static decimal? Of(int present, int absent, int late, int excused, int halfDay)
    {
        var counted = present + absent + late + halfDay;
        if (counted == 0)
        {
            return null;
        }

        var attended = present + late + (halfDay * 0.5m);
        return Math.Round(attended * 100m / counted, 1, MidpointRounding.AwayFromZero);
    }
}
