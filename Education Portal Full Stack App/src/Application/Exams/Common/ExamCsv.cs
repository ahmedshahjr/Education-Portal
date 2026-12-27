namespace EducationPortal.Application.Exams.Common;

/// <summary>Writes one CSV cell for a spreadsheet (EDP-37): quoted when needed, and a leading formula character is stopped from running (CSV injection).</summary>
public static class ExamCsv
{
    public static string Cell(string value)
    {
        var safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return safe.Contains(',') || safe.Contains('"') || safe.Contains('\n') || safe.Contains('\r')
            ? "\"" + safe.Replace("\"", "\"\"") + "\""
            : safe;
    }
}
