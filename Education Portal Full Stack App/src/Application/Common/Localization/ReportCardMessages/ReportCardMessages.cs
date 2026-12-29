using System.Globalization;
using System.Resources;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Common.Localization;

/// <summary>
/// The words printed on a report card PDF (EDP-37), read in the request's language (ADR-005): English, Arabic or Urdu. The texts
/// are in the .resx files beside this class.
/// </summary>
public static class ReportCardMessages
{
    private static readonly ResourceManager Resources = new(typeof(ReportCardMessages).FullName!, typeof(ReportCardMessages).Assembly);

    /// <summary>Report card</summary>
    public static string Title => Get(nameof(Title));

    /// <summary>Report card (continued)</summary>
    public static string TitleContinued => Get(nameof(TitleContinued));

    /// <summary>Subject marks</summary>
    public static string SubjectMarks => Get(nameof(SubjectMarks));

    /// <summary>Exempt</summary>
    public static string Exempt => Get(nameof(Exempt));

    /// <summary>Pending</summary>
    public static string Pending => Get(nameof(Pending));

    /// <summary>Absent</summary>
    public static string Absent => Get(nameof(Absent));

    /// <summary>Passed</summary>
    public static string Passed => Get(nameof(Passed));

    /// <summary>Not passed</summary>
    public static string NotPassed => Get(nameof(NotPassed));

    /// <summary>{0} of {1}</summary>
    public static string MarksOf => Get(nameof(MarksOf));

    /// <summary>grade {0}</summary>
    public static string GradeSuffix => Get(nameof(GradeSuffix));

    /// <summary>Total: {0} of {1}</summary>
    public static string Total => Get(nameof(Total));

    /// <summary>Grade: {0}</summary>
    public static string Grade => Get(nameof(Grade));

    /// <summary>Grade: {0} (grade points {1})</summary>
    public static string GradeWithPoints => Get(nameof(GradeWithPoints));

    /// <summary>Result: {0}</summary>
    public static string ResultLine => Get(nameof(ResultLine));

    /// <summary>Attendance: {0}%</summary>
    public static string Attendance => Get(nameof(Attendance));

    /// <summary>{0}, section {1}</summary>
    public static string Section => Get(nameof(Section));

    /// <summary>Roll number {0}</summary>
    public static string RollNumber => Get(nameof(RollNumber));

    /// <summary>Admission number {0}</summary>
    public static string AdmissionNumber => Get(nameof(AdmissionNumber));

    /// <summary>Class teacher's remarks: {0}</summary>
    public static string TeacherRemarks => Get(nameof(TeacherRemarks));

    /// <summary>Principal's remarks: {0}</summary>
    public static string PrincipalRemarks => Get(nameof(PrincipalRemarks));

    /// <summary>The name of a class level, such as "Class 5".</summary>
    public static string Level(ClassLevel level) => Get($"Level{level}");

    private static string Get(string name) =>
        Resources.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException($"The report card text {name} is missing.");
}
