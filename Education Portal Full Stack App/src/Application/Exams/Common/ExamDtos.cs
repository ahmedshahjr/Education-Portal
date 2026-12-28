using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Common;

/// <summary>An exam term in a list: its name, academic year, campus and grading scale, how many of its mark sheets are approved, and whether it is published.</summary>
public sealed record ExamTermDto(
    Guid Id, string Name, string AcademicYear, Guid CampusId, string CampusName, string GradingScaleName, int PaperCount, int ApprovedCount, bool IsPublished);

/// <summary>One subject paper in a list, with the state of its mark sheet.</summary>
public sealed record MarkSheetSummaryDto(
    Guid PaperId,
    Guid AssessmentId,
    Guid ExamTermId,
    string CourseName,
    DateOnly PaperDate,
    decimal MaximumMarks,
    decimal PassingMarks,
    MarkSheetStatus Status,
    string? ReturnRemarks);

/// <summary>
/// One student's row on a mark sheet: the obtained marks (null while none is entered, and for an exempt student), whether it passed,
/// the roll and admission numbers, the grade the term's scale gives the marks (null when there is none), and the absent and exempt flags.
/// </summary>
public sealed record MarkSheetRowDto(
    Guid StudentId,
    string StudentName,
    decimal? ObtainedMarks,
    bool Passed,
    string? RollNumber,
    string? AdmissionNumber,
    string? Grade,
    bool IsAbsent,
    bool IsExempt,
    string? Remarks);

/// <summary>
/// A mark sheet with its roster, for the teacher's entry grid and the principal's review. The average and pass percentage cover
/// the students who have marks. Editable is true while the teacher may change the marks.
/// </summary>
public sealed record MarkSheetDetailDto(
    Guid PaperId,
    Guid AssessmentId,
    string CourseName,
    DateOnly PaperDate,
    decimal MaximumMarks,
    decimal PassingMarks,
    MarkSheetStatus Status,
    string? ReturnRemarks,
    bool Editable,
    decimal? ClassAverage,
    decimal? PassPercentage,
    IReadOnlyList<MarkSheetRowDto> Rows);
